using Shared.Contracts.Storage;
using Shared.Impl;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace UnitTests.Shared;

/// <summary>
/// Verifies local object access through the production dependency registration.
/// Each test owns an independent application provider and lock registry.
/// Requests share the singleton across separate service scopes.
/// Competing acquisitions retain their handles until assertions complete.
/// Distinct objects can proceed independently.
/// Cancellation must not silently release another workflow's ownership.
/// Repeated disposal must not release a later owner's acquisition.
/// Tests use no database files or remote services.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class LocalStorageLockFactoryTests
{
	[Test]
	public async Task ScopesShareExclusiveAccess()
	{
		using ServiceProvider provider = CreateProvider();
		using IServiceScope first = provider.CreateScope();
		using IServiceScope second = provider.CreateScope();
		IStorageLockFactory storageLockFactory = first.ServiceProvider.GetRequiredService<IStorageLockFactory>();
		IStorageLockFactory other = second.ServiceProvider.GetRequiredService<IStorageLockFactory>();
		Assert.That(other, Is.SameAs(storageLockFactory));
		Task<IStorageLock> waiting;
		await using (await storageLockFactory.Acquire("folder/object.bin"))
		{
			waiting = other.Acquire("folder/object.bin");
			Assert.That(waiting.IsCompleted, Is.False);
		}
		await using IStorageLock next = await waiting.WaitAsync(TimeSpan.FromSeconds(5));
	}

	[Test]
	public async Task DifferentObjectsCanBeAcquiredTogether()
	{
		using ServiceProvider provider = CreateProvider();
		IStorageLockFactory storageLockFactory = provider.GetRequiredService<IStorageLockFactory>();
		await using IStorageLock first = await storageLockFactory.Acquire("one");
		await using IStorageLock second = await storageLockFactory.Acquire("two").WaitAsync(TimeSpan.FromSeconds(5));
		Assert.That(second, Is.Not.SameAs(first));
		Assert.That(first.CancellationToken.CanBeCanceled, Is.False);
	}

	[Test]
	public async Task ConcurrentAcquisitionHasOneOwner()
	{
		using ServiceProvider provider = CreateProvider();
		IStorageLockFactory storageLockFactory = provider.GetRequiredService<IStorageLockFactory>();
		using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(10));
		List<Task<IStorageLock>> pending = Enumerable.Range(0, 32)
			.Select(_ => Task.Run(() => storageLockFactory.Acquire("folder/object.bin", timeout.Token)))
			.ToList();
		while (pending.Count > 0)
		{
			Task<IStorageLock> acquired = await Task.WhenAny(pending);
			await using IStorageLock handle = await acquired;
			pending.Remove(acquired);
			Assert.That(pending.Any(task => task.IsCompleted), Is.False);
		}
	}

	[Test]
	public async Task RepeatedDisposalDoesNotReleaseNextOwner()
	{
		using ServiceProvider provider = CreateProvider();
		IStorageLockFactory storageLockFactory = provider.GetRequiredService<IStorageLockFactory>();
		IStorageLock first = await storageLockFactory.Acquire("folder/object.bin");
		await Task.WhenAll(first.DisposeAsync().AsTask(), first.DisposeAsync().AsTask());
		await using IStorageLock second = await storageLockFactory.Acquire("folder/object.bin").WaitAsync(TimeSpan.FromSeconds(5));
		await first.DisposeAsync();
		await AssertWaitCanBeCancelled(storageLockFactory);
	}

	[Test]
	public async Task CancellationAfterAcquisitionDoesNotReleaseOwnership()
	{
		using ServiceProvider provider = CreateProvider();
		using CancellationTokenSource cancellation = new();
		IStorageLockFactory storageLockFactory = provider.GetRequiredService<IStorageLockFactory>();
		await using IStorageLock handle = await storageLockFactory.Acquire("folder/object.bin", cancellation.Token);
		await cancellation.CancelAsync();
		await AssertWaitCanBeCancelled(storageLockFactory);
	}

	[Test]
	public async Task CancelledAcquisitionDoesNotTakeOwnership()
	{
		using ServiceProvider provider = CreateProvider();
		IStorageLockFactory storageLockFactory = provider.GetRequiredService<IStorageLockFactory>();
		Assert.ThrowsAsync<OperationCanceledException>(() => storageLockFactory.Acquire("folder/object.bin", new CancellationToken(true)));
		await using (await storageLockFactory.Acquire("folder/object.bin"))
		{
			await AssertWaitCanBeCancelled(storageLockFactory);
		}
		await using IStorageLock next = await storageLockFactory.Acquire("folder/object.bin").WaitAsync(TimeSpan.FromSeconds(5));
	}

	private static async Task AssertWaitCanBeCancelled(IStorageLockFactory factory)
	{
		using CancellationTokenSource cancellation = new();
		Task<IStorageLock> waiting = factory.Acquire("folder/object.bin", cancellation.Token);
		Assert.That(waiting.IsCompleted, Is.False);
		await cancellation.CancelAsync();
		Assert.CatchAsync<OperationCanceledException>(() => waiting.WaitAsync(TimeSpan.FromSeconds(5)));
	}

	private static ServiceProvider CreateProvider()
	{
		ServiceCollection services = new();
		services.AddLocalStorageModule();
		return services.BuildServiceProvider(true);
	}
}

using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Synchronization.Impl;
using Synchronization.Impl.Services;

namespace UnitTests.Synchronization;

[TestFixture(Category = "Local")]
public sealed class SynchronizationGateTests
{
	[Test]
	public async Task RepeatedDisposeCannotReleaseTheNextOperation()
	{
		ServiceCollection services = new ServiceCollection();
		services.AddDatabaseSynchronization();
		using ServiceProvider provider = services.BuildServiceProvider();
		using IServiceScope firstScope = provider.CreateScope();
		using IServiceScope secondScope = provider.CreateScope();
		SynchronizationGate gate = firstScope.ServiceProvider.GetRequiredService<SynchronizationGate>();
		SynchronizationGate other = secondScope.ServiceProvider.GetRequiredService<SynchronizationGate>();
		using IDisposable first = await gate.Enter(CancellationToken.None);
		Task<IDisposable> pending = other.Enter(CancellationToken.None);
		Assert.That(pending.IsCompleted, Is.False);
		first.Dispose();
		using IDisposable second = await pending.WaitAsync(TimeSpan.FromSeconds(5));
		first.Dispose();

		using CancellationTokenSource cancellation = new CancellationTokenSource();
		Task<IDisposable> waiting = gate.Enter(cancellation.Token);
		Assert.That(waiting.IsCompleted, Is.False);
		cancellation.Cancel();
		Assert.CatchAsync<OperationCanceledException>(async () => await waiting);
		second.Dispose();
		using IDisposable next = await gate.Enter(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5));
	}
}

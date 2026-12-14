using Business.Core.Entities;
using Business.Models.Exceptions;
using NUnit.Framework;
using Reporting.Contracts.Exceptions;
using Synchronization.Contracts.Adapters.Master;
using Synchronization.Contracts.Services.Synchronizations;

namespace UnitTests.Business.Models;

/// <summary>
/// Verifies the public constructor pairs for domain exceptions.
/// Both forms describe the same failure to callers.
/// An omitted cause leaves InnerException empty.
/// A supplied cause retains the original exception instance.
/// Schema versions and synchronization reasons survive wrapping.
/// Tests exercise the contracts without starting services.
/// Separate Master tests cover translation of caught failures.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class CustomExceptionTests
{
	private const string Message = "Invalid input.";
	private readonly Exception _cause = new FormatException("Invalid format.");

	[Test]
	public void MessageConstructors_PreserveMessageAndCause()
	{
		AssertPair(new CurrencyNotFoundException(Message), new CurrencyNotFoundException(Message, _cause), Message);
		AssertPair(new ElementNotFoundException(Message), new ElementNotFoundException(Message, _cause), Message);
		AssertPair(new GroupNotFoundException(Message), new GroupNotFoundException(Message, _cause), Message);
		AssertPair(new InvalidCurrencyCodeException(Message), new InvalidCurrencyCodeException(Message, _cause), Message);
		AssertPair(new InvalidCurrencyException(Message), new InvalidCurrencyException(Message, _cause), Message);
		AssertPair(new InvalidElementException(Message), new InvalidElementException(Message, _cause), Message);
		AssertPair(new InvalidGroupException(Message), new InvalidGroupException(Message, _cause), Message);
		AssertPair(new InvalidSyncBatchException(Message), new InvalidSyncBatchException(Message, _cause), Message);
		AssertPair(new InvalidReportDefinitionException(Message), new InvalidReportDefinitionException(Message, _cause), Message);
	}

	[Test]
	public void MasterBusy_PreservesFixedMessageAndCause() =>
		AssertPair(new MasterBusyException(), new MasterBusyException(_cause), "The Master database is busy. Try synchronizing again later.");

	[Test]
	public void IncompatibleSchema_PreservesBothVersionsAndCause()
	{
		IncompatibleSchemaException original = new(3, 2);
		IncompatibleSchemaException wrapped = new(3, 2, _cause);
		AssertPair(original, wrapped, "Unsupported database schema version 2. Expected version 3.");
		Assert.That((original.ExpectedVersion, original.ActualVersion), Is.EqualTo((3, 2)));
		Assert.That((wrapped.ExpectedVersion, wrapped.ActualVersion), Is.EqualTo((3, 2)));
	}

	[Test]
	public void MasterRequest_PreservesReasonAndCause()
	{
		const SynchronizationStopReason reason = SynchronizationStopReason.Timeout;
		MasterRequestException original = new(reason, Message);
		MasterRequestException wrapped = new(reason, Message, _cause);
		AssertPair(original, wrapped, Message);
		Assert.That(original.Reason, Is.EqualTo(reason));
		Assert.That(wrapped.Reason, Is.EqualTo(reason));
	}

	private void AssertPair(BaseException original, BaseException wrapped, string message)
	{
		Assert.That(original.Message, Is.EqualTo(message));
		Assert.That(wrapped.Message, Is.EqualTo(message));
		Assert.That(original.InnerException, Is.Null);
		Assert.That(wrapped.InnerException, Is.SameAs(_cause));
	}
}

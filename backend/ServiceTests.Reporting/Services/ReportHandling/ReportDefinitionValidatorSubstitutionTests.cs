using DataAccess.Contracts;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NUnit.Framework;
using Reporting.Contracts.Exceptions;
using Reporting.Contracts.Services;
using Reporting.Contracts.Services.Definition;
using Reporting.Contracts.Validation;
using Reporting.Impl;
using Shared.Impl;

namespace ServiceTests.Reporting.Services.ReportHandling;

/// <summary>
/// Verifies validator substitution at the public conversion service boundary.
/// Registers normal production composition before overriding the validator.
/// Both conversion directions must invoke the injected dependency.
/// A substitute failure propagates without replacing its domain meaning.
/// Conversion from a definition validates before catalog cleanup.
/// Conversion to a definition validates after structural deserialization.
/// No database calls or persistence are needed for these checks.
/// Scope and provider lifetimes are disposed after each case.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class ReportDefinitionValidatorSubstitutionTests
{
	[TestCase(false)]
	[TestCase(true)]
	public async Task Conversion_UsesSubstitutedValidator(bool fromDefinition)
	{
		IReportDefinitionValidator validator = Substitute.For<IReportDefinitionValidator>();
		InvalidReportDefinitionException failure = new("Substituted validation failure.");
		validator.When(item => item.Validate(Arg.Any<ReportDefinitionInfo>())).Do(_ => throw failure);
		ILocalUnitOfWork unit = Substitute.For<ILocalUnitOfWork>();
		ServiceCollection services = new();
		services.AddSharedModule();
		services.AddReportingModule();
		IUnitOfWorkFactory factory = Substitute.For<IUnitOfWorkFactory>();
		factory.CreateLocal().Returns(unit);
		services.AddScoped<IUnitOfWorkFactory>(_ => factory);
		services.AddScoped<IReportDefinitionValidator>(_ => validator);
		await using ServiceProvider provider = services.BuildServiceProvider(true);
		await using AsyncServiceScope scope = provider.CreateAsyncScope();
		IReportHandlingService service = scope.ServiceProvider.GetRequiredService<IReportHandlingService>();
		unit.ClearReceivedCalls();
		ReportDefinitionInfo definition = new()
		{
			MetadataInfo = new ReportMetadataInfo(), Category = new ReportSelectionInfo(),
			Correspondent = new ReportSelectionInfo(), Project = new ReportSelectionInfo()
		};
		InvalidReportDefinitionException? actual;
		if (fromDefinition)
		{
			actual = Assert.ThrowsAsync<InvalidReportDefinitionException>(async () => await service.ConvertFromDefinition(definition, true));
			validator.Received(1).Validate(definition);
		}
		else
		{
			const string json = """
				{"MetadataInfo":{},"Category":{},"Correspondent":{},"Project":{}}
				""";
			actual = Assert.ThrowsAsync<InvalidReportDefinitionException>(async () => await service.ConvertToDefinition(json));
			validator.Received(1).Validate(Arg.Any<ReportDefinitionInfo>());
		}
		Assert.That(actual, Is.SameAs(failure));
		Assert.That(unit.ReceivedCalls(), Is.Empty);
	}
}

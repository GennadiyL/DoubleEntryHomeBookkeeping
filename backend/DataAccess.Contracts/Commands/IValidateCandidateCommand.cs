namespace DataAccess.Contracts.Commands;

public interface IValidateCandidateCommand
{
	/// <summary>
	/// Checks the downloaded Candidate database integrity and compatibility before preparation.
	/// </summary>
	[Obsolete("Use Validate with an explicit candidate unit of work.")]
	public Task Validate(CancellationToken cancellationToken = default);

	public Task Validate(IAppUnitOfWork candidate, CancellationToken cancellationToken = default);
}

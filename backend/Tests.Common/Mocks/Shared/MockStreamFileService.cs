using Tests.Common.Factories;

namespace Tests.Common.Mocks.Shared;

/// <summary>
/// Supplies isolated streams to services that require the FileStream contract.
/// Ignores requested application paths and never opens a database or user file.
/// Each call creates an independently owned scratch stream with fixed input bytes.
/// DeleteOnClose removes the scratch file when the caller disposes its stream.
/// The service remains responsible for ordinary stream lifetime and cancellation.
/// Fixtures can inspect business outputs without implementing a virtual filesystem.
/// ReadContent supplies download payloads independently of DAL metadata mocks.
/// Database persistence and filesystem replacement are covered by technology tests.
/// </summary>
public sealed class MockStreamFileService : MockFileService
{
	public byte[] ReadContent { get; set; } = [1, 2, 3, 4];

	public MockStreamFileService() : base(SharedMockFactory.DateTimeService) { }

	public override FileStream Open(
		string path,
		FileMode mode,
		FileAccess access,
		FileShare share) => Open(path, new FileStreamOptions
		{
			Mode = mode,
			Access = access,
			Share = share
		});

	public override FileStream Open(string path, FileStreamOptions options)
	{
		FileStream stream = new(
			Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")),
			FileMode.CreateNew,
			FileAccess.ReadWrite,
			FileShare.None,
			4096,
			FileOptions.Asynchronous | FileOptions.DeleteOnClose);
		if (options.Access == FileAccess.Read)
		{
			stream.Write(ReadContent);
			stream.Position = 0;
		}
		return stream;
	}
}

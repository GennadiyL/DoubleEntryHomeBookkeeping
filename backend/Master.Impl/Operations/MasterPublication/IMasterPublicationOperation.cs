using Business.Models.Entities.Administration;
using Exchange.Models.Databases;
using Master.Impl.Operations.MasterRegistry;

namespace Master.Impl.Operations.MasterPublication;

internal interface IMasterPublicationOperation
{
	public Task<string> Run(
		Owner owner,
		CreateMasterParam param,
		MasterAccess access);
}

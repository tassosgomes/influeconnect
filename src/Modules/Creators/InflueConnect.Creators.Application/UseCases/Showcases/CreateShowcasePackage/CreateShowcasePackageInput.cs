using InflueConnect.Creators.Application.UseCases.Showcases.Common;

namespace InflueConnect.Creators.Application.UseCases.Showcases.CreateShowcasePackage;

public sealed record CreateShowcasePackageInput(Guid AccountId, PackageFieldsInput Fields);

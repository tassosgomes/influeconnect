using InflueConnect.Creators.Application.UseCases.Showcases.Common;

namespace InflueConnect.Creators.Application.UseCases.Showcases.UpdateShowcasePackage;

public sealed record UpdateShowcasePackageInput(ShowcasePackageTarget Target, PackageFieldsInput Fields);

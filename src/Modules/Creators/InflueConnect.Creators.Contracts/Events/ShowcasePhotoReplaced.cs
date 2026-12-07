using InflueConnect.SharedKernel.SeedWork;

namespace InflueConnect.Creators.Contracts.Events;

public sealed record ShowcasePhotoReplaced(string? PreviousKey, string UploadKey) : IntegrationEvent(Type)
{
    public const string Type = "vitrine.foto_substituida.v1";
}

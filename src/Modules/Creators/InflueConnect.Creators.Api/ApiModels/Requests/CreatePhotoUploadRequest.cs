using System.Text.Json.Serialization;

namespace InflueConnect.Creators.Api.ApiModels.Requests;

internal sealed record CreatePhotoUploadRequest(
    [property: JsonRequired] string ContentType, [property: JsonRequired] int SizeInBytes);

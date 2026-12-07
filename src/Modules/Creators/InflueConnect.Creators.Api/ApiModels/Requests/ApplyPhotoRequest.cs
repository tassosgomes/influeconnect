using System.Text.Json.Serialization;

namespace InflueConnect.Creators.Api.ApiModels.Requests;

internal sealed record ApplyPhotoRequest(
    [property: JsonRequired] Guid UploadId, [property: JsonRequired] ApplyPhotoRequest.CropRequest Crop)
{
    internal sealed record CropRequest(
        [property: JsonRequired] int X, [property: JsonRequired] int Y, [property: JsonRequired] int Size);
}

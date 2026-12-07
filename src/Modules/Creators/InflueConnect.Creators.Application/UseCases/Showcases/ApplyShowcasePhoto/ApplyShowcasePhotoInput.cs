using InflueConnect.Creators.Application.Interfaces;
namespace InflueConnect.Creators.Application.UseCases.Showcases.ApplyShowcasePhoto;

public sealed record ApplyShowcasePhotoInput(Guid AccountId, Guid UploadId, PhotoCrop Crop);

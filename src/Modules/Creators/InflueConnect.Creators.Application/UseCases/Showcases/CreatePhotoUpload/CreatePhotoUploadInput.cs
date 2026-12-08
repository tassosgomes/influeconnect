namespace InflueConnect.Creators.Application.UseCases.Showcases.CreatePhotoUpload;

public sealed record CreatePhotoUploadInput(Guid AccountId, string ContentType, int SizeInBytes);

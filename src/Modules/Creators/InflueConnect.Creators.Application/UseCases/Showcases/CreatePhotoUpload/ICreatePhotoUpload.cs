using InflueConnect.SharedKernel.Application;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Application.UseCases.Showcases.CreatePhotoUpload;

public interface ICreatePhotoUpload : IUseCase<CreatePhotoUploadInput, Result<PhotoUploadOutput>>;

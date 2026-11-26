using FluentValidation;
using Qubriq.Application.Fleet.Dtos;

namespace Qubriq.Application.Fleet.Validators;

public class CreateVehicleRequestValidator : AbstractValidator<CreateVehicleRequest>
{
    public CreateVehicleRequestValidator()
    {
        RuleFor(x => x.RegistrationNumber).NotEmpty().MaximumLength(30);
        RuleFor(x => x.VehicleType).NotEmpty().MaximumLength(60);
        RuleFor(x => x.CapacityKg).GreaterThan(0).LessThanOrEqualTo(100000);
        RuleFor(x => x.CargoLengthCm).GreaterThan(0).LessThanOrEqualTo(3000);
        RuleFor(x => x.CargoWidthCm).GreaterThan(0).LessThanOrEqualTo(500);
        RuleFor(x => x.CargoHeightCm).GreaterThan(0).LessThanOrEqualTo(500);
    }
}

public class CreateDriverRequestValidator : AbstractValidator<CreateDriverRequest>
{
    public CreateDriverRequestValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.LicenseNumber).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Phone).NotEmpty().MaximumLength(30);
    }
}

public class AllocateShipmentsRequestValidator : AbstractValidator<AllocateShipmentsRequest>
{
    public AllocateShipmentsRequestValidator()
    {
        RuleFor(x => x.ShipmentIds).NotEmpty();
    }
}

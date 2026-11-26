using FluentValidation;
using Qubriq.Application.Shipments.Dtos;

namespace Qubriq.Application.Shipments.Validators;

public class CargoItemRequestValidator : AbstractValidator<CargoItemRequest>
{
    public CargoItemRequestValidator()
    {
        RuleFor(x => x.Description).NotEmpty().MaximumLength(150);
        RuleFor(x => x.WeightKg).GreaterThan(0).LessThanOrEqualTo(50000);
        RuleFor(x => x.LengthCm).GreaterThan(0).LessThanOrEqualTo(2000);
        RuleFor(x => x.WidthCm).GreaterThan(0).LessThanOrEqualTo(500);
        RuleFor(x => x.HeightCm).GreaterThan(0).LessThanOrEqualTo(500);
        RuleFor(x => x.Quantity).GreaterThan(0).LessThanOrEqualTo(1000);
    }
}

public class CreateShipmentRequestValidator : AbstractValidator<CreateShipmentRequest>
{
    public CreateShipmentRequestValidator()
    {
        RuleFor(x => x.SenderName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.RecipientName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.RecipientEmail).NotEmpty().EmailAddress().MaximumLength(200);
        RuleFor(x => x.PickupLocation).NotEmpty().MaximumLength(250);
        RuleFor(x => x.DropLocation).NotEmpty().MaximumLength(250);
        RuleFor(x => x.PickupLatitude).InclusiveBetween(-90, 90);
        RuleFor(x => x.PickupLongitude).InclusiveBetween(-180, 180);
        RuleFor(x => x.DropLatitude).InclusiveBetween(-90, 90);
        RuleFor(x => x.DropLongitude).InclusiveBetween(-180, 180);
        RuleFor(x => x.DeliveryDeadlineUtc).GreaterThan(DateTime.UtcNow.AddMinutes(-5));
        RuleFor(x => x.CargoItems).NotEmpty();
        RuleForEach(x => x.CargoItems).SetValidator(new CargoItemRequestValidator());
    }
}

public class UpdateShipmentRequestValidator : AbstractValidator<UpdateShipmentRequest>
{
    public UpdateShipmentRequestValidator()
    {
        RuleFor(x => x.SenderName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.RecipientName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.RecipientEmail).NotEmpty().EmailAddress().MaximumLength(200);
        RuleFor(x => x.PickupLocation).NotEmpty().MaximumLength(250);
        RuleFor(x => x.DropLocation).NotEmpty().MaximumLength(250);
        RuleFor(x => x.CargoItems).NotEmpty();
        RuleForEach(x => x.CargoItems).SetValidator(new CargoItemRequestValidator());
    }
}

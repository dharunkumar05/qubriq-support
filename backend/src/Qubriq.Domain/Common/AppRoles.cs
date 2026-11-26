namespace Qubriq.Domain.Common;

public static class AppRoles
{
    public const string Admin = "Admin";
    public const string Dispatcher = "Dispatcher";
    public const string BookingCustomer = "BookingCustomer";
    public const string ShipmentRecipient = "ShipmentRecipient";

    public static readonly string[] All =
    [
        Admin,
        Dispatcher,
        BookingCustomer,
        ShipmentRecipient
    ];
}

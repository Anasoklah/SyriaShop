namespace SyriaShop.Domain;

public sealed record OrderLine(Guid ProductId, string ProductNameEn, string ProductNameAr,
    decimal UnitPrice, int Quantity);

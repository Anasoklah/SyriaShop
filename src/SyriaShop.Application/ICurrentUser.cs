namespace SyriaShop.Application;

public interface ICurrentUser
{
    Guid UserId { get; }

    bool IsAdmin { get; }
}

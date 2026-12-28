using Core.Entities;

namespace Core.IServices.IAuth;

public interface ITokenService
{
    string CreateToken(User user);

    

}
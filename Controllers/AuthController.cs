using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Text;
using ChecklistCSharp.Models;
using ChecklistCSharp.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;

namespace ChecklistCSharp.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController(IConfiguration configuration, IUserService userService)
        : ControllerBase
    {
        private readonly IConfiguration _configuration = configuration;

        private readonly IUserService _userService = userService;

        private async Task<string> CreateAndReturnToken(User user)
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.ASCII.GetBytes(_configuration["Jwt:Key"]!);
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Name),
                new Claim(ClaimTypes.Email, user.Email),
            };

            var claimsIdentity = new ClaimsIdentity(claims, "ApplicationCookie");
            var claimsPrincipal = new ClaimsPrincipal(claimsIdentity);

            await HttpContext.SignInAsync("ApplicationCookie", claimsPrincipal);

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = DateTime.UtcNow.AddHours(1),
                Issuer = _configuration["Jwt:Issuer"],
                Audience = _configuration["Jwt:Audience"],
                SigningCredentials = new SigningCredentials(
                    new SymmetricSecurityKey(key),
                    SecurityAlgorithms.HmacSha256Signature
                ),
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }

        [HttpPost("login")]
        public ActionResult<string> Login([FromBody] AuthRequest request)
        {
            var user = _userService.GetUserByCredentials(request.Email, request.Password);
            if (user == null)
            {
                return Unauthorized("Invalid email or password.");
            }

            var token = CreateAndReturnToken(user);
            return Ok(new { Token = token, User = user });
        }

        [HttpPost("register")]
        public ActionResult<User> Register([FromBody] AuthRequest request)
        {
            if (_userService.GetUserByEmail(request.Email) != null)
            {
                return BadRequest("Email is already registered.");
            }

            var newUser = new User
            {
                Name = request.Name ?? "Unnamed",
                Email = request.Email,
                Password = request.Password,
            };

            _userService.AddUser(newUser);

            var token = CreateAndReturnToken(newUser);
            return Ok(new { Token = token, User = newUser });
        }

        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync("ApplicationCookie");

            return NoContent();
        }
    }
}

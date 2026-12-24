using Core.Data;
using Core.Dto.User;
using Core.Entities;
using Core.IServices.IAuth;
using Core.Result;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;
using System.Text.Json;
using Microsoft.Data.SqlClient;

namespace Core.Services.Auth

{

    public class UserRegisterService:IUserRegisterService
    {
        private const string purpose = "register";   // label for OTP notes in Redis (used in Chunk 3)
        private const int PendingMinutes = 15;       // how long the user's details wait in Redis (Chunk 3)
        private const int MinimumAge = 13;           // youngest allowed age (used by IsOldEnough)


        private readonly AppDbContext _context;
        private readonly IOtpService _otpService;
        private readonly IPasswordHasher<User> _passwordHasher;
        private readonly IDatabase _redis;

        public UserRegisterService(
            AppDbContext context,
            IOtpService otpService,
            IPasswordHasher<User> passwordHasher,
            IConnectionMultiplexer redis)
        {
            _context = context;
            _otpService = otpService;
            _passwordHasher = passwordHasher;
            _redis = redis.GetDatabase();
        }

        public async Task<ServiceResult> StartRegistrationAsync(CreateUserDto dto)
        {
            var email = NormalizeEmail(dto.Email); // why showing error 
            var phone = dto.PhoneNumber.Trim();

            if (!IsOldEnough(dto.DOB))
                return ServiceResult.Fail($"You must be minimum {MinimumAge} years old.");  /// to check where minimum age is decleared 
            var matches = await _context.Database
                .SqlQuery<int>($@"SELECT COUNT(*) AS Value
                                  FROM Users
                                  WHERE Email = {email} OR PhoneNumber = {phone}")
                .SingleAsync();

            if (matches > 0)
                return ServiceResult.Fail("This email or phone number cannot be used.");
            var otpSent = await _otpService.SendOtpAsync(purpose, email);
            if (!otpSent)
                return ServiceResult.Fail("Please wait a min tbefore asking for new Otp");
            var tempUser = new User
            {
                UserName = dto.UserName.Trim(),
                Email = dto.Email,
                PhoneNumber = dto.PhoneNumber.Trim(),
                PasswordHash = ""
            };

            var passwordHash = _passwordHasher.HashPassword(tempUser, dto.Password);

            // 5. Park the details on the Redis board
            var pending = new PendingRegistration
            {
                UserName = tempUser.UserName,
                Email = email,
                PhoneNumber = phone,
                DOB = dto.DOB,
                PasswordHash = passwordHash
            };
            await _redis.StringSetAsync(
                PendingKey(email),
                JsonSerializer.Serialize(pending),
                TimeSpan.FromMinutes(PendingMinutes));

            return ServiceResult.Ok();

        }
        public async Task<ServiceResult> CompleteUserRegistrationAsync(String email, string otp)
        {
            email = NormalizeEmail(email);
            var IsOtpCorrect = await _otpService.VerifyOtpAsync(purpose, email, otp.Trim());
            if (!IsOtpCorrect)
                return ServiceResult.Fail("Invalid or expired OTP.");

            var saved = await _redis.StringGetAsync(PendingKey(email));
            if (saved.IsNullOrEmpty)
                return ServiceResult.Fail("Registration data is invalid. Please start again.");

            var pending = JsonSerializer.Deserialize<PendingRegistration>(saved.ToString());
            if (pending == null)
                return ServiceResult.Fail("Registration data is invalid. Please start again");

            var maches = await _context.Database.SqlQuery<int>(
                $@"SELECT COUNT(*) AS Value
                            FROM Users
                            WHERE Email= {pending.Email} or PhoneNumber={pending.PhoneNumber}").SingleAsync();

            var id = Guid.NewGuid();
            var now = DateTime.UtcNow;

            try
            {
                await _context.Database.ExecuteSqlInterpolatedAsync(
                    $@"INSERT INTO Users (ID , UserName , Email , PhoneNumber , DOB , PasswordHash ,Create_at, Last_Edited, Is_SupuerUser, Is_Suspended, Is_Active, Is_deleted) 
                        VALUES ({id} , {pending.UserName}, {pending.Email}, {pending.PhoneNumber}, {pending.DOB}, {pending.PasswordHash},
                         {now}, {now}, 0, 0, 1, 0)
                       ");
            }
            catch (SqlException ex) when (ex.Number is 2601 or 2627)
                {
                return ServiceResult.Fail("This Email or PhoneNumber cannot be used. Please retry with different credentials. ");
                }

            await _redis.KeyDeleteAsync(PendingKey(email));

            return ServiceResult.Ok();
            
        }





        // Lowercase + trim, so "User@Mail.com " and "user@mail.com" become the same text
        private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

        // True if the person is at least MinimumAge years old
        private static bool IsOldEnough(DateOnly dateOfBirth)
        {
            if (dateOfBirth.Year < 1900) return false;            // missing or unrealistic date → reject

            var today = DateOnly.FromDateTime(DateTime.UtcNow);   // today's date (UTC = world time)
            if (dateOfBirth > today) return false;                // born in the future → reject

            var age = today.Year - dateOfBirth.Year;              // rough age: just subtract the years
            if (dateOfBirth > today.AddYears(-age)) age--;        // birthday not reached yet this year → one year less

            return age >= MinimumAge;                             // old enough?
        }
        // Label of the Redis note that holds the user's details
        private static string PendingKey(string email) => $"pending:register:{email}";

        // The details we park on the Redis board until the OTP is verified
        private class PendingRegistration
        {
            public string UserName { get; set; } = "";
            public string Email { get; set; } = "";
            public string PhoneNumber { get; set; } = "";
            public DateOnly DOB { get; set; }
            public string PasswordHash { get; set; } = "";   // NEVER the plain password
        }

    }
}

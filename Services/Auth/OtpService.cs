
using System.Security.Cryptography;   // gives us secure random numbers and HMAC (the scrambler)
using System.Text;                    // lets us convert text to bytes and back
using Core.IServices.IAuth;           // so we can see IOtpService and IEmailSenderService
using Core.Settings;                  // so we can see OtpSettings (the rulebook)
using Microsoft.Extensions.Options;   // gives us IOptions, used to read the settings
using StackExchange.Redis;            // the Redis tools (IDatabase, HashEntry, etc.)

namespace Core.Services.Auth          // the "address" of this file in the project
{
    // ": IOtpService" means this class promises to have every method in that interface
    public class OtpService : IOtpService
    {
        private readonly IDatabase _db;                   // our connection to the Redis notice board
        private readonly IEmailSenderService _emailSender; // the postman who sends emails
        private readonly OtpSettings _settings;           // the rulebook (expiry, max attempts, etc.)

        // The constructor runs when the class is created. It asks for the 3 things it needs.
        public OtpService(IConnectionMultiplexer redis, IEmailSenderService emailSender, IOptions<OtpSettings> options)
        {
            _db = redis.GetDatabase();      // take the Redis connection and get the database to work with
            _emailSender = emailSender;     // keep the postman so other methods can use him
            _settings = options.Value;      // take the actual settings values out of the "options" wrapper
        }

        // Builds the label of a note, e.g. "otp:register:user@mail.com"
        // "static" = it doesn't need any class data, it just turns inputs into text
        private static string BuildKey(string purpose, string email) =>
            $"otp:{purpose}:{email.Trim().ToLowerInvariant()}";
        // Trim() removes spaces around the email, ToLowerInvariant() makes it lowercase

        // ================= SEND OTP =================
        // Returns true if the OTP was sent, false if the user must wait
        public async Task<bool> SendOtpAsync(string purpose, string email)
        {
            var key = BuildKey(purpose, email);        // label for the OTP note
            var cooldownKey = key + ":cooldown";       // label for the "please wait" note

            // Try to stick the "please wait" note. It auto-disappears after the cooldown seconds.
            // When.NotExists = only stick it if there is no such note already.
            var allowed = await _db.StringSetAsync(
                cooldownKey,                                          // the label of the note
                "1",                                                  // the content (any value, we only care that it exists)
                TimeSpan.FromSeconds(_settings.ResendCooldownSeconds), // how long before it self-destructs
                When.NotExists);                                      // only write if it doesn't exist yet

            // If the note already existed, the user asked too soon
            if (!allowed) return false;                // stop here and say "not sent"

            // Pick a random 6-digit number between 100000 and 999999, then turn it into text
            var otp = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();

            // Save the scrambled code and a "wrong tries" counter on the board
            await _db.HashSetAsync(key, new[]
            {
                new HashEntry("hash", HashOtp(otp, email)),   // field 1: the scrambled OTP (not the real one)
                new HashEntry("attempts", 0)                  // field 2: wrong tries so far = 0
            });

            // Make the note self-destruct after the expiry time (e.g. 5 minutes)
            await _db.KeyExpireAsync(key, TimeSpan.FromMinutes(_settings.ExpiryMinutes));

            try   // "try" = attempt the risky part (sending email can fail)
            {
                // Ask the postman to deliver the REAL code to the user
                await _emailSender.SendAsync(
                    email,                                                              // who receives it
                    "Your verification code",                                           // email subject
                    $"Your OTP is {otp}. It expires in {_settings.ExpiryMinutes} minutes."); // email body
            }
            catch   // runs only if sending failed
            {
                // Remove both notes so the user isn't stuck waiting for an email that never left
                await _db.KeyDeleteAsync(new RedisKey[] { key, cooldownKey });
                throw;   // pass the error upward so we still see what went wrong
            }

            return true;   // everything worked: OTP stored and emailed
        }

        // ================= VERIFY OTP =================
        // Returns true only if the OTP is correct
        public async Task<bool> VerifyOtpAsync(string purpose, string email, string otp)
        {
            var key = BuildKey(purpose, email);   // label of the note we want to find

            // Read the scrambled code from the note
            var storedHash = await _db.HashGetAsync(key, "hash");

            // If there is no note (expired or never sent), the code can't be correct
            if (storedHash.IsNullOrEmpty) return false;

            // Add 1 to the "wrong tries" counter and get the new number back
            var attempts = await _db.HashIncrementAsync(key, "attempts");

            // Too many tries? Tear up the note so nobody can keep guessing
            if (attempts > _settings.MaxAttempts)
            {
                await _db.KeyDeleteAsync(key);   // delete the note
                return false;                    // answer: not correct
            }

            // Scramble what the user typed and compare it with the scrambled note.
            // FixedTimeEquals compares in a way that doesn't leak hints through timing.
            var isCorrect = CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(storedHash.ToString()),   // the note on the board, as bytes
                Encoding.UTF8.GetBytes(HashOtp(otp, email)));    // the user's code, scrambled, as bytes

            // If correct, tear up the note so this OTP can never be used twice
            if (isCorrect) await _db.KeyDeleteAsync(key);

            return isCorrect;   // true = correct, false = wrong
        }

        // ================= SCRAMBLER =================
        // Turns "482913" into unreadable text like "A91F3C..." using a secret key
        private string HashOtp(string otp, string email)
        {
            // Create the scrambler (HMAC) using our secret from user secrets.
            // "using var" = clean it up automatically when this method ends.
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(_settings.Secret));

            // The text to scramble: the email and the code joined together
            var data = $"{email.Trim().ToLowerInvariant()}:{otp}";

            // Scramble it, then turn the result into readable hex text (letters and numbers)
            return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(data)));
        }
    }
}
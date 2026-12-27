
using CloudOpsBlazor.Components;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Supabase.Gotrue;
using System.Net.Http;
using System.Net.Http.Headers;
using static System.Net.WebRequestMethods;

namespace CloudOpsBlazor.Services
{
    public class AuthService
    {
        private readonly Supabase.Client _supabase;
        private readonly ProtectedSessionStorage _storage;
        private readonly HttpClient _httpClient;

        public AuthService(Supabase.Client supabase, ProtectedSessionStorage storage, HttpClient httpClient)
        {
            _supabase = supabase;
            _storage = storage;
            _httpClient = httpClient;
        }

        public event Action? OnAuthStateChanged;

        private void NotifyAuthStateChanged()
        {
            OnAuthStateChanged?.Invoke();
        }

        public string? UserId { get; private set; } = "Logged Out";

        public async Task<bool> Login(string email, string password)
        {
            try
            {
                var session = await _supabase.Auth.SignIn(email, password);

                UserId = session.User.Id;
                await _storage.SetAsync("UserId", UserId);

                NotifyAuthStateChanged();

                return session?.User != null;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Login failed: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> LoadUser()
        {
            try
            {
                var result = await _storage.GetAsync<string>("UserId");

                UserId = result.Success && !string.IsNullOrWhiteSpace(result.Value)
                    ? result.Value
                    : "Logged Out";

                NotifyAuthStateChanged();

                return UserId != "Logged Out";
            }
            catch (Exception ex)
            {
                UserId = "Logged Out";
                return false;
            }
        }

        public async Task<string> Register(
            string email,
            string password,
            string displayName)
        {
            try
            {
                var options = new SignUpOptions
                {
                    Data = new Dictionary<string, object>
            {
                { "display_name", displayName }
            }
                };

                // Register with Supabase
                var signupResponse = await _supabase.Auth.SignUp(
                    email,
                    password,
                    options
                );

                if (signupResponse?.User == null)
                    return "Registration failed.";

                // Get Supabase UUID
                string supabaseUserId = signupResponse.User.Id;

                // Create profile
                AppUser user = new AppUser
                {
                    UserId = supabaseUserId,
                    Email = email,
                    ProfileName = displayName,
                    ProfilePicture = null,
                    ProfileDescription = null
                };

                // Send profile to your API
                var apiResponse = await _httpClient.PostAsJsonAsync(
                    "Authentication/AddUser",
                    user
                );

                if (!apiResponse.IsSuccessStatusCode)
                {
                    string error = await apiResponse.Content.ReadAsStringAsync();

                    return $"Profile creation failed: {apiResponse.StatusCode} - {error}";
                }
                else
                {
                    UserId = supabaseUserId;
                    await _storage.SetAsync("UserId", UserId);

                    NotifyAuthStateChanged();
                    return "Registration successful!";
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
                return ex.Message;
            }
        }

        public async Task<string> CheckStorage()
        {
            var result = await _storage.GetAsync<string>("UserId");

            Console.WriteLine("===== PROTECTED STORAGE CHECK =====");
            Console.WriteLine($"Success: {result.Success}");
            Console.WriteLine($"UserId: {result.Value ?? "NULL"}");
            Console.WriteLine("===================================");

            if (!result.Success)
                return null;

            return result.Value;
        }



        /*public async Task<string> UpdateAccount( I. GIVE. UP
            string? email = null,
            string? displayName = null,
            string? description = null,
            string? profilePicture = null)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(UserId) || UserId == "Logged Out")
                    return "You must be logged in.";

                // Only update Supabase Auth when Auth fields have changed.
                if (!string.IsNullOrWhiteSpace(email) ||
                    !string.IsNullOrWhiteSpace(displayName))
                {
                    var attrs = new UserAttributes();

                    if (!string.IsNullOrWhiteSpace(email))
                    {
                        attrs.Email = email.Trim();
                        Console.WriteLine($"Updating email to: '{attrs.Email}'");
                    }

                    if (!string.IsNullOrWhiteSpace(displayName))
                    {
                        attrs.Data = new Dictionary<string, object>
                        {
                            { "Display name", displayName.Trim() }
                        };
                    }

                    await _supabase.Auth.Update(attrs);
                }

                // Update the application profile.
                var dto = new UpdateAccountDto
                {
                    ProfileName = string.IsNullOrWhiteSpace(displayName) ? null : displayName.Trim(),
                    ProfileDescription = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
                    ProfilePicture = profilePicture,
                    Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim()
                };

                var response = await _httpClient.PutAsJsonAsync(
                    $"Accounts/updateprofile/{Uri.EscapeDataString(UserId)}",
                    dto
                );

                if (!response.IsSuccessStatusCode)
                    return "Supabase updated, but profile update failed.";

                return "Account updated successfully!";
            }
            catch (Exception ex)
            {
                Console.WriteLine($"UpdateAccount error: {ex}");
                return $"Account update failed: {ex.Message}";
            }
        }*/


    }



    /*public class AuthService
    {
        private readonly Supabase.Client _supabase;
        private readonly ProtectedLocalStorage _storage;
        private readonly HttpClient _http;

        public AuthService(
            Supabase.Client supabase,
            ProtectedLocalStorage storage,
            HttpClient http)
        {
            _supabase = supabase;
            _storage = storage;
            _http = http;
        }

        public string? UserId { get; private set; }

        public async Task<bool> Login(string email, string password)
        {
            try
            {
                var session = await _supabase.Auth.SignIn(email, password);

                if (session?.User == null || string.IsNullOrEmpty(session.AccessToken))
                    return false;

                UserId = session.User.Id;

                await _storage.SetAsync("UserId", UserId);
                await _storage.SetAsync("AccessToken", session.AccessToken);

                SetToken(session.AccessToken);

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Login failed: {ex.Message}");
                return false;
            }
        }

        public async Task LoadUser()
        {
            var user = await _storage.GetAsync<string>("UserId");
            var token = await _storage.GetAsync<string>("AccessToken");

            UserId = user.Success ? user.Value : null;

            if (token.Success && !string.IsNullOrEmpty(token.Value))
                SetToken(token.Value);
        }

        private void SetToken(string token)
        {
            _http.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);
        }

        public async Task Logout()
        {
            await _supabase.Auth.SignOut();

            await _storage.DeleteAsync("UserId");
            await _storage.DeleteAsync("AccessToken");

            _http.DefaultRequestHeaders.Authorization = null;

            UserId = null;
        }

        public async Task<string> Register(
            string email,
            string password,
            string displayName)
        {
            try
            {
                var options = new SignUpOptions
                {
                    Data = new Dictionary<string, object>
                {
                    { "display_name", displayName }
                }
                };

                var response = await _supabase.Auth.SignUp(
                    email, password, options);

                if (response?.User == null)
                    return "Registration failed.";

                return "Registration successful!";
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
                return ex.Message;
            }
        }
    }*/
}

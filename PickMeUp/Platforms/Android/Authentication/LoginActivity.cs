using System.Text;
using System.Text.Json;
using Android.App;
using Android.Content;
using Android.OS;
using Android.Widget;
using PickMeUp.Platforms.Android.Net;
using PickMeUp.Shared.DTO;
using PickMeUp.Shared.Validation.Login;
using static Microsoft.Maui.ApplicationModel.Platform;
using Button = Android.Widget.Button;
using SecureStorage = Microsoft.Maui.Storage.SecureStorage;
using Intent = Android.Content.Intent;
using PickMeUp.Platforms.Android.RoleSelection;
namespace PickMeUp.Platforms.Android.Authentication
{
    [Activity(Label = "Login", Theme = "@style/MainTheme", MainLauncher = true, NoHistory = true)]
    public class LoginActivity : Activity
    {

        private EditText _phoneInput = null!;
        private EditText _passwordInput = null!;
        private Button _loginButton = null!;
        private Button _signupButton = null!;

        private static readonly JsonSerializerOptions JsonOpts = new() 
        { 
            PropertyNameCaseInsensitive = true
        };

        protected override async void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);

            // If we have a token, skip login
            var existingToken = await SecureStorage.GetAsync("auth_token");
            if (!string.IsNullOrEmpty(existingToken))
            {
                var intent = new Intent(this, typeof(RoleSelectionActivity));
                intent.AddFlags(ActivityFlags.ClearTask | ActivityFlags.NewTask);
                StartActivity(intent);
                Finish(); // safety
                return;
            }

            SetContentView(Resource.Layout.login_layout);

            _phoneInput = FindViewById<EditText>(Resource.Id.phoneInput) ?? throw new InvalidOperationException("Missing phoneInput in layout.");
            _passwordInput = FindViewById<EditText>(Resource.Id.passwordInput) ?? throw new InvalidOperationException("Missing passwordInput in layout.");
            _loginButton = FindViewById<Button>(Resource.Id.loginButton) ?? throw new InvalidOperationException("Missing loginButton in layout.");
            _signupButton = FindViewById<Button>(Resource.Id.signupButton) ?? throw new InvalidOperationException("Missing signupButton in layout.");

            //Creates the chain for validation
            IPhoneFormatStrategy phoneStrategy = new IsraelPhoneStrategy();
            var loginChain = new NotEmptyHandler();
            loginChain
                .SetNext(new PhoneFormatHandler(phoneStrategy))
                .SetNext(new PasswordPolicyHandler());

            //Handles SignupButtonClick
            _signupButton.Click += (_, __) =>
            {
                StartActivity(new Intent(this, typeof(SignupActivity)));
            };

            //Handles Login Button Clicked
            _loginButton.Click += async (_, __) =>
            {
                var phone = _phoneInput.Text?.Trim() ?? "";
                var password = _passwordInput.Text?.Trim() ?? "";

                // run validation chain
                var err = loginChain.Handle(new LoginInput(phone, password));
                if (err != null) 
                { 
                    Toast.MakeText(this, err, ToastLength.Short)?.Show();
                    return;
                }

                try
                {
                    //Creates a payload to check if the entered input is correct
                    var payload = new 
                    { PhoneNumber = phone, Password = password };
                    var json = JsonSerializer.Serialize(payload);
                    using var content = new StringContent(json, Encoding.UTF8, "application/json");

                    using var response = await UriClient.Client.PostAsync("api/auth/login", content);
                    var responseBody = await response.Content.ReadAsStringAsync();

                    if (!responseBody.TrimStart().StartsWith('{'))
                    {
                        Toast.MakeText(this, "Server returned an unexpected response.", ToastLength.Long)?.Show();
                        return;
                    }

                    if (!response.IsSuccessStatusCode)
                    {
                        Toast.MakeText(this, $"Login failed: {responseBody}", ToastLength.Long)?.Show();
                        return;
                    }

                    //Check the response of the check

                    var loginResponse = JsonSerializer.Deserialize<LoginResponseDto>(responseBody, JsonOpts);
                    if (loginResponse is not null && !string.IsNullOrWhiteSpace(loginResponse.Token))
                    {
                        await SecureStorage.SetAsync("auth_token", loginResponse.Token);
                        await SecureStorage.SetAsync("user_id", loginResponse.UserId.ToString());
                        Toast.MakeText(this, "Login successful!", ToastLength.Short)?.Show();

                        var intent = new Intent(this, typeof(RoleSelectionActivity));
                        intent.AddFlags(ActivityFlags.ClearTask | ActivityFlags.NewTask);
                        StartActivity(intent);
                        Finish();
                    }
                    else
                    {
                        Toast.MakeText(this, "Invalid server response", ToastLength.Short)?.Show();
                    }
                }
                catch (Exception ex)
                {
                    Toast.MakeText(this, ex.Message, ToastLength.Long)?.Show();
                }
            };
        }
        protected override async void OnResume()
        {
            base.OnResume();
            var token = await SecureStorage.GetAsync("auth_token");
            if (!string.IsNullOrEmpty(token))
            {
                var intent = new Intent(this, typeof(RoleSelectionActivity));
                intent.AddFlags(ActivityFlags.ClearTask | ActivityFlags.NewTask);
                StartActivity(intent);
                Finish();
            }
        }

    }
}

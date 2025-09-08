using System.Runtime.Versioning;
using System.Text;
using System.Text.Json;
using Android.App;
using Android.Content;
using Android.OS;
using Android.Widget;
using PickMeUp.Platforms.Android.Net;
using PickMeUp.Shared.Validation.Signup;
using AUri = Android.Net.Uri;
using Button = Android.Widget.Button;

namespace PickMeUp.Platforms.Android.Authentication
{
    [SupportedOSPlatform("android")]
    [Activity(Label = "Sign Up", Theme = "@style/MainTheme")]
    public class SignupActivity : Activity
    {
        // UI
        private EditText fullNameInput = null!;
        private EditText phoneInput = null!;
        private EditText idNumberInput = null!;
        private EditText passwordInput = null!;
        private EditText confirmPasswordInput = null!;
        private Button idScanButton = null!;
        private Button licenseScanButton = null!;
        private Button signupButton = null!;
        private Button backToLoginButton = null!;
        private ImageView profileImage = null!;
        private Button uploadPhotoButton = null!;

        // State
        private bool _idScanAccepted = false;
        private bool _licenseScanAccepted = false;
        private string? _profilePhoto;
        private const int PickImageId = 1000;

        private static readonly JsonSerializerOptions JsonOpts = new() 
        { PropertyNameCaseInsensitive = true };

        protected override void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);
            SetContentView(Resource.Layout.signup_layout);

            // Bind views
            fullNameInput = FindViewById<EditText>(Resource.Id.fullNameInput) ?? throw new InvalidOperationException("Missing fullNameInput.");
            phoneInput = FindViewById<EditText>(Resource.Id.phoneInput) ?? throw new InvalidOperationException("Missing phoneInput.");
            idNumberInput = FindViewById<EditText>(Resource.Id.idNumberInput) ?? throw new InvalidOperationException("Missing idNumberInput.");
            passwordInput = FindViewById<EditText>(Resource.Id.passwordInput) ?? throw new InvalidOperationException("Missing passwordInput.");
            confirmPasswordInput = FindViewById<EditText>(Resource.Id.confirmPasswordInput) ?? throw new InvalidOperationException("Missing confirmPasswordInput.");
            idScanButton = FindViewById<Button>(Resource.Id.idScanButton) ?? throw new InvalidOperationException("Missing idScanButton.");
            licenseScanButton = FindViewById<Button>(Resource.Id.licenseScanButton) ?? throw new InvalidOperationException("Missing licenseScanButton.");
            signupButton = FindViewById<Button>(Resource.Id.signupButton) ?? throw new InvalidOperationException("Missing signupButton.");
            backToLoginButton = FindViewById<Button>(Resource.Id.backToLoginButton) ?? throw new InvalidOperationException("Missing backToLoginButton.");
            profileImage = FindViewById<ImageView>(Resource.Id.profileImage) ?? throw new InvalidOperationException("Missing profileImage.");
            uploadPhotoButton = FindViewById<Button>(Resource.Id.uploadPhotoButton) ?? throw new InvalidOperationException("Missing uploadPhotoButton.");

            // Default red until accepted
            idScanButton.SetBackgroundColor(global::Android.Graphics.Color.ParseColor("#F44336"));
            licenseScanButton.SetBackgroundColor(global::Android.Graphics.Color.ParseColor("#F44336"));

            //Handles ID scan button click(placeholder)
            idScanButton.Click += (_, __) =>
            {
                _idScanAccepted = true;
                idScanButton.SetBackgroundColor(global::Android.Graphics.Color.ParseColor("#4CAF50"));
                Toast.MakeText(this, "ID Accepted ", ToastLength.Short)?.Show();
            };

            //Handles drivers license scan click(placeholder)
            licenseScanButton.Click += (_, __) =>
            {
                _licenseScanAccepted = true;
                licenseScanButton.SetBackgroundColor(global::Android.Graphics.Color.ParseColor("#4CAF50"));
                Toast.MakeText(this, "Driver's License Accepted ", ToastLength.Short)?.Show();
            };

            //Upload picture button click
            uploadPhotoButton.Click += (_, __) =>
            {
                var intent = new Intent();
                intent.SetType("image/*");
                intent.SetAction(Intent.ActionGetContent);
                StartActivityForResult(Intent.CreateChooser(intent, "Select Profile Picture"), PickImageId);
            };

            //Handles back to login button click
            backToLoginButton.Click += (_, __) =>
            {
                StartActivity(new Intent(this, typeof(LoginActivity)));
                Finish();
            };

            // Creates validation click
            var signupChain = new RequiredFieldsHandler();
            signupChain
                .SetNext(new SignupPhoneHandler())
                .SetNext(new SignupPasswordPolicyHandler())
                .SetNext(new PasswordsMatchHandler())
                .SetNext(new IdScanRequiredHandler());

            //Handles signup button click
            signupButton.Click += async (_, __) =>
            {
                var name = fullNameInput.Text?.Trim() ?? "";
                var phone = phoneInput.Text?.Trim() ?? "";
                var idNumber = idNumberInput.Text?.Trim() ?? "";
                var password = passwordInput.Text?.Trim() ?? "";
                var confirmPassword = confirmPasswordInput.Text?.Trim() ?? "";

                var input = new SignupInput(
                    name, phone, idNumber, password, confirmPassword,
                    _idScanAccepted, _licenseScanAccepted
                );

                var err = signupChain.Handle(input);
                if (err != null) 
                { 
                    Toast.MakeText(this, err, ToastLength.Short)?.Show();
                    return;
                }

                var dto = new
                {
                    FullName = name,
                    PhoneNumber = phone,
                    NationalId = idNumber,
                    Password = password,
                    IdScanAccepted = _idScanAccepted,
                    LicenseScanAccepted = _licenseScanAccepted,
                    ProfilePhotoUrl = _profilePhoto
                };

                try
                {
                    var json = JsonSerializer.Serialize(dto);
                    using var content = new StringContent(json, Encoding.UTF8, "application/json");
                    using var resp = await UriClient.Client.PostAsync("api/auth/register", content);

                    if (resp.IsSuccessStatusCode)
                    {
                        Toast.MakeText(this, "Account created", ToastLength.Short)?.Show();
                        StartActivity(new Intent(this, typeof(LoginActivity)));
                        Finish();
                    }
                    else
                    {
                        var error = await resp.Content.ReadAsStringAsync();
                        Toast.MakeText(this, $"Signup failed: {error}", ToastLength.Long)?.Show();
                    }
                }
                catch (Exception ex)
                {
                    Toast.MakeText(this, $"Error: {ex.Message}", ToastLength.Long)?.Show();
                }
            };
        }

        //Handles photo selection
        protected override async void OnActivityResult(int requestCode, Result resultCode, Intent? data)
        {
            base.OnActivityResult(requestCode, resultCode, data);

            if (requestCode == PickImageId && resultCode == Result.Ok && data?.Data is AUri uri)
            {
                profileImage.SetImageURI(uri);

                Stream? tmp = ContentResolver?.OpenInputStream(uri);
                if (tmp is null) { Toast.MakeText(this, "Could not read selected image.", ToastLength.Short)?.Show(); return; }
                using Stream stream = tmp;

                using var ms = new MemoryStream();
                await stream.CopyToAsync(ms);
                _profilePhoto = Convert.ToBase64String(ms.ToArray());
            }
        }
    }
}

namespace Content_Repurposing_Engine.ViewModels
{
    public class AuthPageViewModel
    {
        public LoginViewModel Login { get; set; } = new LoginViewModel();
        public RegisterViewModel Register { get; set; } = new RegisterViewModel();
    }
}

namespace NotesManager.Domain.Models.Account
{
    public class AccountViewModel
    {
        public AccountUpdate AccountUpdate { get; set; } = null!;
        public ChangePasswordModel ChangePassword { get; set; } = null!;
    }
}

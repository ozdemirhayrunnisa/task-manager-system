using Xunit;
using TaskManagerSystem;

namespace TaskManagerSystem.Tests
{
    // Şifre hash ve doğrulama fonksiyonlarını test eden sınıf
    public class PasswordHelperTests
    {
        // Şifrenin hash'lenip doğru şekilde doğrulanabildiğini test eder
        [Fact]
        public void Password_Should_Hash_And_Verify_Correctly()
        {
            // Örnek şifre
            string myPassword = "User123!";
            // Şifreyi hash'le
            string hashed = PasswordHelper.HashPassword(myPassword);
            // Hash'lenmiş şifreyi orijinal şifre ile doğrula
            bool isValid = PasswordHelper.VerifyPassword(myPassword, hashed);

            // Doğrulama sonucunun başarılı olduğunu kontrol et
            Assert.True(isValid);
        }
    }
}

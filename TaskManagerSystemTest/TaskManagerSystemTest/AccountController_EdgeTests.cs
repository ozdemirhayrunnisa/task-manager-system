using Microsoft.AspNetCore.Mvc;
using TaskManagerSystem.Controllers;
using TaskManagerSystem.Models;
using Xunit;

namespace TaskManagerSystem.Tests
{
    // Account controller için uç durum (edge case) senaryolarını test eden sınıf
    public class AccountController_EdgeTests : TestBase
    {
        // Boş alanlarla kayıt yapılmaya çalışıldığında uyarı mesajı döndürülmesini test eder
        [Fact]
        public void Register_WithEmptyFields_ShouldReturnRequiredFieldErrorMessage()
        {
            // Test veritabanı ve controller'ı hazırla
            var context = GetDatabase();
            var controller = new AccountController(context);
            SetupControllerContext(controller);

            // Boş isim ve email ile kayıt dene
            var result = controller.Register("", "", "123", "123", "User");

            // ViewResult döndüğünü ve doğru hata mesajını içerdiğini kontrol et
            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.Equal("Lütfen tüm alanları doldurun!", controller.ViewBag.Message);
        }

        // Şifre ve şifre tekrarı eşleşmediğinde hata mesajı döndürülmesini test eder
        [Fact]
        public void Register_WhenPasswordsDoNotMatch_ShouldReturnErrorMessage()
        {
            // Test ortamını hazırla
            var context = GetDatabase();
            var controller = new AccountController(context);
            SetupControllerContext(controller);

            // Farklı şifrelerle kayıt dene
            var result = controller.Register("Test", "test@test.com", "123", "456", "User");

            // Şifre uyuşmazlığı mesajının döndüğünü doğrula
            Assert.Equal("Şifreler eşleşmiyor!", controller.TempData["Message"]);
        }

        // Sistemde kayıtlı olan bir email ile tekrar kayıt yapılmaya çalışıldığında hata mesajı döndürülmesini test eder
        [Fact]
        public void Register_WithExistingEmail_ShouldReturnDuplicateEmailMessage()
        {
            // Veritabanına mevcut kullanıcı ekle
            var context = GetDatabase();
            context.Users.Add(new User { Email = "duplicate@test.com", Name = "User", Password = "123" });
            context.SaveChanges();

            var controller = new AccountController(context);
            SetupControllerContext(controller);

            // Aynı email ile yeni kayıt dene
            controller.Register("New User", "duplicate@test.com", "123", "123", "User");

            // Tekrarlanan email hata mesajını doğrula
            Assert.Equal("Bu email zaten kayıtlı!", controller.TempData["Message"]);
        }

        // Yanlış kullanıcı bilgileriyle login denemesinde hata mesajı döndürülmesini test eder
        [Fact]
        public void Login_WithInvalidCredentials_ShouldReturnFailureMessage()
        {
            // Boş veritabanı ile controller oluştur
            var context = GetDatabase();
            var controller = new AccountController(context);
            SetupControllerContext(controller);

            // Hatalı bilgilerle giriş dene
            var result = controller.Login("notfound@test.com", "wrongpass");

            // Login hata mesajını doğrula
            Assert.Equal("Hatalı email veya şifre!", controller.TempData["Message"]);
        }
    }
}

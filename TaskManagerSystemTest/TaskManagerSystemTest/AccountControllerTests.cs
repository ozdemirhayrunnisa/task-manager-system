using Microsoft.AspNetCore.Mvc;
using TaskManagerSystem.Controllers;
using Xunit;

namespace TaskManagerSystem.Tests
{
    // Account controller'ın temel fonksiyonlarını test eden sınıf
    public class AccountControllerTests : TestBase
    {
        // Aynı email ile kayıt yapılmaya çalışıldığında hata mesajı döndürülmesini test eder
        [Fact]
        public void Register_ExistingEmail_ShouldReturnError()
        {
            // Test veritabanı oluştur
            var context = GetDatabase();
            // Veritabanına örnek kullanıcı ekle
            context.Users.Add(new Models.User { Email = "test@test.com", Password = "123", Name = "User" });
            context.SaveChanges();

            // Controller'ı oluştur ve ayarla
            var controller = new AccountController(context);
            SetupControllerContext(controller);

            // Aynı email ile kayıt olmayı dene
            controller.Register("Name", "test@test.com", "123", "123", "User");

            // Beklenen hata mesajının döndürüldüğünü doğrula
            Assert.Equal("Bu email zaten kayıtlı!", controller.TempData["Message"]);
        }

        // Hatalı giriş bilgileriyle login denemesinde hata mesajı döndürülmesini test eder
        [Fact]
        public void Login_WithInvalidCredentials_ShouldReturnError()
        {
            // Boş veritabanı ile controller oluştur
            var context = GetDatabase();
            var controller = new AccountController(context);
            SetupControllerContext(controller);

            // Olmayan bir kullanıcı ile giriş dene
            var result = controller.Login("unknown@test.com", "123");

            // Hata mesajının döndürüldüğünü doğrula
            Assert.Equal("Hatalı email veya şifre!", controller.TempData["Message"]);
        }
    }
}

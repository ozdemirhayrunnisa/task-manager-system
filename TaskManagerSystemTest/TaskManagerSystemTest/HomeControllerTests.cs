using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using TaskManagerSystem.Controllers;
using TaskManagerSystem.Models;
using Xunit;

namespace TaskManagerSystem.Tests
{
    // Home controller'ın temel fonksiyonlarını test eden sınıf
    public class HomeControllerTests : TestBase
    {
        // Logger için mock nesnesi
        private readonly Mock<ILogger<HomeController>> _mockLogger;
        // Test edilecek controller nesnesi
        private readonly HomeController _controller;

        // Test sınıfı her başlatıldığında mock logger ve controller oluşturur
        public HomeControllerTests()
        {
            _mockLogger = new Mock<ILogger<HomeController>>();
            _controller = new HomeController(_mockLogger.Object);
        }

        // Logout işleminin Account/Login sayfasına yönlendirme yaptığını test eder
        [Fact]
        public void Logout_ShouldRedirectToAccountLogin()
        {
            // Logout metodunu çağır
            var result = _controller.Logout();
            // Sonucun RedirectToActionResult tipinde olduğunu doğrula
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            // Login action'ına yönlendirme yapıldığını kontrol et
            Assert.Equal("Login", redirectResult.ActionName);
        }

        // Error sayfasının ErrorViewModel ile birlikte döndürüldüğünü test eder
        [Fact]
        public void Error_ShouldReturnViewWithErrorViewModel()
        {
            // Controller context'ini ayarla
            SetupControllerContext(_controller);
            // Error metodunu çağır
            var result = _controller.Error();
            // ViewResult döndüğünü kontrol et
            var viewResult = Assert.IsType<ViewResult>(result);
            // Model'in ErrorViewModel tipinde olduğunu doğrula
            Assert.IsAssignableFrom<ErrorViewModel>(viewResult.ViewData.Model);
        }
    }
}

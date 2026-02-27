using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Moq;
using System;
using System.Linq;
using TaskManagerSystem.Controllers;
using TaskManagerSystem.Models;
using Xunit;

namespace TaskManagerSystem.Tests
{
    // Tasks controller'ın temel fonksiyonlarını test eden sınıf
    public class TasksControllerTests : TestBase
    {
        // Boş başlık ile görev oluşturmaya çalışıldığında veritabanına kayıt yapılmamasını test eder
        [Fact]
        public void Create_WithEmptyTitle_ShouldNotSaveToDatabase()
        {
            // Test veritabanı ve controller oluştur
            var context = GetDatabase();
            var controller = new TasksController(context, new Mock<IWebHostEnvironment>().Object);
            SetupControllerContext(controller);

            // Boş başlık ile görev oluşturmayı dene
            controller.Create("", "Desc", 1, DateTime.Now, TimeSpan.Zero, null, 1);

            // Veritabanında hiç görev oluşmadığını doğrula
            Assert.Equal(0, context.Tasks.Count());
        }

        // Olmayan bir görevi silmeye çalışıldığında NotFound sonucu döndürülmesini test eder
        [Fact]
        public void Delete_NonExistentTask_ShouldReturnNotFound()
        {
            // Test ortamını hazırla
            var context = GetDatabase();
            var controller = new TasksController(context, new Mock<IWebHostEnvironment>().Object);
            SetupControllerContext(controller);
            // Kullanıcı ID'sini session'a kaydet
            controller.HttpContext.Session.SetInt32("UserId", 1);

            // Var olmayan görev ID'si ile silme işlemi dene
            var result = controller.Delete(999);

            // NotFound sonucu döndürüldüğünü kontrol et
            Assert.IsType<NotFoundResult>(result);
        }

        // Geçersiz dosya formatı ile ek yüklenmeye çalışıldığında hata mesajı döndürülmesini test eder
        [Fact]
        public void UploadAttachment_WithInvalidExtension_ShouldReturnFailureMessage()
        {
            // Test ortamını hazırla
            var context = GetDatabase();
            var controller = new TasksController(context, new Mock<IWebHostEnvironment>().Object);
            SetupControllerContext(controller);
            controller.HttpContext.Session.SetInt32("UserId", 1);

            // Geçersiz uzantıya sahip dosya mock'u oluştur
            var fileMock = new Mock<IFormFile>();
            fileMock.Setup(_ => _.FileName).Returns("danger.exe");
            fileMock.Setup(_ => _.Length).Returns(100);

            // Dosya yükleme işlemini dene ve JSON sonucunu al
            var result = controller.UploadAttachment(1, fileMock.Object) as JsonResult;
            var jsonValues = new RouteValueDictionary(result.Value);

            // İşlemin başarısız olduğunu ve format hatası mesajı içerdiğini doğrula
            Assert.False((bool)jsonValues["success"]);
            Assert.Contains("formatı hatalı", (string)jsonValues["message"]);
        }
    }
}

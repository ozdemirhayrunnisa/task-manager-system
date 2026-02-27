using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using TaskManagerSystem.Controllers;
using TaskManagerSystem.Data;
using TaskManagerSystem.Models;
using Xunit;


namespace TaskManagerSystem.Tests
{
    // Tasks controller için uç durum (edge case) senaryolarını test eden sınıf
    public class TasksController_EdgeTests : TestBase
    {
        // Her test için benzersiz in-memory veritabanı oluşturur
        private AppDbContext GetDatabase()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;
            return new AppDbContext(options);
        }

        // Maksimum dosya boyutunu aşan ek yüklenmeye çalışıldığında hata mesajı döndürülmesini test eder
        [Fact]
        public void UploadAttachment_ExceedingSizeLimit_ShouldReturnFailure()
        {
            // Test ortamını hazırla
            var context = GetDatabase();
            var controller = new TasksController(context, new Mock<Microsoft.AspNetCore.Hosting.IWebHostEnvironment>().Object);
            SetupControllerContext(controller);
            controller.HttpContext.Session.SetInt32("UserId", 1);

            // 15MB boyutunda dosya mock'u oluştur (limiti aşan)
            var fileMock = new Mock<IFormFile>();
            fileMock.Setup(_ => _.FileName).Returns("huge.pdf");
            fileMock.Setup(_ => _.Length).Returns(15 * 1024 * 1024);

            // Dosya yükleme işlemini dene ve sonucu kontrol et
            var result = controller.UploadAttachment(1, fileMock.Object) as JsonResult;
            var jsonValues = new RouteValueDictionary(result.Value);

            // İşlemin başarısız olduğunu ve boyut hata mesajı içerdiğini doğrula
            Assert.False((bool)jsonValues["success"]);
            Assert.Contains("boyutu", (string)jsonValues["message"]);
        }

        // Başka kullanıcıya ait görevi düzenlemeye çalışıldığında Unauthorized sonucu döndürülmesini test eder
        [Fact]
        public void Edit_TaskOwnedByAnotherUser_ShouldReturnUnauthorized()
        {
            // Başka kullanıcıya ait görev oluştur
            var context = GetDatabase();
            context.Tasks.Add(new UserTask { Id = 10, UserId = 99, Title = "Not Mine" });
            context.SaveChanges();

            // Farklı kullanıcı ile controller oluştur
            var controller = new TasksController(context, new Mock<Microsoft.AspNetCore.Hosting.IWebHostEnvironment>().Object);
            SetupControllerContext(controller);
            controller.HttpContext.Session.SetInt32("UserId", 1);

            // Başkasının görevini düzenlemeyi dene
            var result = controller.Edit(10, "Hack", "Desc", 1, 0, DateTime.Now, TimeSpan.Zero, null, null);

            // Unauthorized sonucu döndürüldüğünü doğrula
            Assert.IsType<UnauthorizedResult>(result);
        }


  

    }
}
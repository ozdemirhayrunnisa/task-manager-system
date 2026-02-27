using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Moq;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using TaskManagerSystem.Data;

namespace TaskManagerSystem.Tests
{
    // Tüm test sınıfları için ortak yöntemleri sağlayan temel sınıf
    public abstract class TestBase
    {
        // Her test için benzersiz in-memory veritabanı oluşturur
        protected AppDbContext GetDatabase()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;
            return new AppDbContext(options);
        }

        // Controller'ların çalışması için gerekli HTTP context ve TempData ayarlarını yapar
        protected void SetupControllerContext(Controller controller)
        {
            // Boş bir HTTP bağlamı (Context) oluşturur; isteğe dair tüm bilgiler (User, Session vb.) burada tutulur.
            var httpContext = new DefaultHttpContext();

            // View'lara veri aktarırken kullanılan meta veri yapısını (boş olarak) hazırlar.
            var modelMetadataProvider = new EmptyModelMetadataProvider();

            // Controller'dan View tarafına veri göndermeyi sağlayan ViewData sözlüğünü oluşturur.
            var viewData = new ViewDataDictionary(modelMetadataProvider, new ModelStateDictionary());

            // Bir sonraki isteğe veri taşımak için kullanılan TempData'yı, sahte bir veri sağlayıcısı ile oluşturur.
            var tempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>());

            // Hazırlanan httpContext nesnesini, test edilecek controller'ın ana bağlamı (ControllerContext) olarak atar.
            controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

            // Controller içindeki ViewData özelliğini yukarıda hazırladığımız nesne ile eşleştirir.
            controller.ViewData = viewData;

            // Controller içindeki TempData özelliğini yukarıda hazırladığımız nesne ile eşleştirir.
            controller.TempData = tempData;

            // Test sırasında 'HttpContext.Session' komutu çağrıldığında hata (NullReference) alınmaması için sahte bir Session atar.
            httpContext.Session = new MockSession();
        }

        // Test amaçlı basit session implementasyonu
        public class MockSession : ISession
        {
            // Session verilerini bellekte tutan sözlük
            private readonly Dictionary<string, byte[]> _sessionStorage = new();
            public bool IsAvailable => true;
            // Her session için benzersiz ID üretir
            public string Id => Guid.NewGuid().ToString();
            public IEnumerable<string> Keys => _sessionStorage.Keys;
            // Session'daki tüm verileri temizler
            public void Clear() => _sessionStorage.Clear();
            // Asenkron commit işlemi (test için boş)
            public Task CommitAsync(CancellationToken ct = default) => Task.CompletedTask;
            // Asenkron yükleme işlemi (test için boş)
            public Task LoadAsync(CancellationToken ct = default) => Task.CompletedTask;
            // Belirtilen anahtara sahip veriyi session'dan siler
            public void Remove(string key) => _sessionStorage.Remove(key);
            // Session'a anahtar-değer çifti ekler veya günceller
            public void Set(string key, byte[] value) => _sessionStorage[key] = value;
            // Belirtilen anahtara sahip değeri almaya çalışır
            public bool TryGetValue(string key, out byte[] value) => _sessionStorage.TryGetValue(key, out value);
        }
    }
}

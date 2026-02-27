using TaskManagerSystem.Data;
using TaskManagerSystem.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;

namespace TaskManagerSystem.Controllers
{
    public class TasksController : Controller
    {
        private readonly AppDbContext _context; //Veritabanı
        private readonly IWebHostEnvironment _environment; //Dosyaları wwwroot altına kaydetmek için

        public TasksController(AppDbContext context, IWebHostEnvironment environment)  //Bu iki servis Dependency Injection ile alınır.
        {
            _context = context;
            _environment = environment;
        }
        /// <summary>
        /// Ana sayfa - görev listesini getirir
        /// </summary>
        /// <returns></returns> 

        public IActionResult Index()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var userRole = HttpContext.Session.GetString("UserRole");

            if (userId == null)
                return RedirectToAction("Login", "Account");

            List<UserTask> tasks;

            if (userRole == "Admin")
            {
                // Admin: Tüm görevleri, atanan kullanıcıyı ve atayan kişiyi getirir.
                tasks = _context.Tasks
                    .Include(t => t.User)          // Görevin atandığı kullanıcı
                    .Include(t => t.Creator)       // Görevi oluşturan/atayan kişi 
                    .Include(t => t.Attachments)   // Dosya ekleri
                    .OrderByDescending(t => t.Id)  // Yeniden eskiye sıralama 
                    .ToList();

                ViewBag.IsAdmin = true;
            }
            else
            {
                // User: Sadece kendine atananları ve atayan kişiyi getirir.
                tasks = _context.Tasks
                    .Include(t => t.Creator)       // Admin ismini yazdırmak için gerekli 
                    .Include(t => t.Attachments)   // Dosya ekleri
                    .Where(t => t.UserId == userId)
                    .OrderByDescending(t => t.Id)  // Yeniden eskiye sıralama 
                    .ToList();

                ViewBag.IsAdmin = false;
            }

            return View(tasks);
        }

        [HttpGet]
        public IActionResult Create()
        {
            var userRole = HttpContext.Session.GetString("UserRole");

            if (userRole == "Admin") //sadece admin görev atayabilir
            {
                ViewBag.Users = _context.Users.ToList(); //liste hailnde göster
            }

            return View();
        }

        /// <summary>
        /// yeni görev oluşturur
        /// </summary>
        /// <param name="title"></param>
        /// <param name="description"></param>
        /// <param name="category"></param>
        /// <param name="dueDate"></param>
        /// <param name="dueTime"></param>
        /// <param name="attachments"></param>
        /// <param name="assignedUserId"></param>
        /// <returns></returns>
        [HttpPost]
        public IActionResult Create(string title, string description, int category, DateTime dueDate, TimeSpan dueTime, List<IFormFile> attachments, int? assignedUserId)
        {
            //Başlık boş olamaz
            if (string.IsNullOrWhiteSpace(title))
            {
                return View();
            }

            // Oturumdaki kullanıcı bilgilerini al
            var currentUserId = HttpContext.Session.GetInt32("UserId");
            var userRole = HttpContext.Session.GetString("UserRole");

            if (currentUserId == null) return RedirectToAction("Login", "Account");

            // targetUserId: Görevin kime atandığını tutar.
            int targetUserId = currentUserId.Value;

            // Admin başkasına görev atayabilir
            if (userRole == "Admin" && assignedUserId.HasValue)
            {
                targetUserId = assignedUserId.Value;
            }
            //yeni görevi döndür
            var newTask = new UserTask
            {
                Title = title,
                Description = string.IsNullOrEmpty(description) ? "" : description,
                Category = category,
                Status = 0,
                DueDate = dueDate,
                DueTime = dueTime,
                UserId = targetUserId, // Görevin sahibi (Atanan kişi)
                CreatedByUserId = currentUserId.Value // Görevi OLUŞTURAN kişi (Sistemdeki Admin/User)
            };

            _context.Tasks.Add(newTask);
            _context.SaveChanges();

            if (attachments != null && attachments.Count > 0)
            {
                foreach (var file in attachments)
                {
                    UploadFileInternal(file, newTask.Id, currentUserId.Value); //Dosya yükleme işlemi için ayrı bir metod
                }
            }

            return RedirectToAction("Index");
        }

        /// <summary>
        /// görev düzenleme sayfasını getirir
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpGet]
        public IActionResult Edit(int id)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var userRole = HttpContext.Session.GetString("UserRole");

            if (userId == null) return RedirectToAction("Login", "Account"); //bir userId atanmadıysa giriş yapmadıysa giriş ekranına


            var task = _context.Tasks
                .Include(t => t.Attachments) // Görevi ekleriyle birlikte getir
                .FirstOrDefault(t => t.Id == id);

            if (task == null) return NotFound();

            //Normal kullanıcı başkasının görevini göremez/düzenleyemez
            if (userRole != "Admin" && task.UserId != userId)
            {
                return Unauthorized();
            }

            // Eğer düzenleyen kişi Admin ise, reassign (yeniden atama) 
            // yapabilmesi için tüm kullanıcı listesini gönderiyoruz.
            if (userRole == "Admin")
            {
                ViewBag.Users = _context.Users.ToList();
            }

            return View(task);
        }

        // POST: Edit İşlemi
        [HttpPost]
        public IActionResult Edit(int id, string title, string description, int category, int status, DateTime dueDate, TimeSpan dueTime, List<IFormFile> attachments, int? assignedUserId)
        {
            var userId = HttpContext.Session.GetInt32("UserId"); // Oturumdaki kullanıcı ID'sini alır
            var userRole = HttpContext.Session.GetString("UserRole"); // Oturumdaki kullanıcı rolünü alır

            if (userId == null) return RedirectToAction("Login", "Account"); //bir userId atanmadıysa giriş yapmadıysa giriş ekranına

            var existingTask = _context.Tasks.FirstOrDefault(t => t.Id == id); //veritabanında buldugu ilk id
            if (existingTask == null) return NotFound();

            //Yetki kontrolü - Kullanıcı Admin değilse ve görevin sahibi değilse erişimi engelle
            if (userRole != "Admin" && existingTask.UserId != userId) return Unauthorized();

            // Temel alanları güncelle
            existingTask.Title = title;
            existingTask.Description = description ?? "";
            existingTask.Category = category;
            existingTask.Status = status;
            existingTask.DueDate = dueDate;
            existingTask.DueTime = dueTime;

            // Admin başka bir kullanıcıya görev atayabilir
            if (userRole == "Admin" && assignedUserId.HasValue)
            {
                existingTask.UserId = assignedUserId.Value;
            }

            _context.Tasks.Update(existingTask);
            _context.SaveChanges();

            //  Düzenleme sırasında yeni dosya yükleme 
            if (attachments != null && attachments.Count > 0)
            {
                foreach (var file in attachments)
                {
                    UploadFileInternal(file, existingTask.Id, userId.Value);
                }
            }

            return RedirectToAction("Index");
        }
        /// <summary>
        /// Dosya yükleme metodu
        /// </summary>
        /// <param name="taskId"></param>
        /// <param name="file"></param>
        /// <returns></returns>
        [HttpPost]
        public IActionResult UploadAttachment(int taskId, IFormFile file) //hangi göreve ekleneceği ve dosya
        {
            var userId = HttpContext.Session.GetInt32("UserId"); //Sistemde bir kullanıcının giriş yapıp yapmadığını kontrol eder.
            if (userId == null) return Json(new { success = false, message = "Oturum açın." }); //Eğer UserId session'da bulunamazsa (null ise), 
            if (file == null || file.Length == 0)                                               //kullanıcıya "Oturum açın" mesajı gönderilir ve işlem burada durur.
                return Json(new { success = false, message = "Dosya seçilmedi." });   //Kullanıcı "Yükle" butonuna bastığında dosya seçmemişse 
                                                                                      //veya boş bir dosya gönderilmişse hata döndürür.
            var result = UploadFileInternal(file, taskId, userId.Value);

            if (result) //eğer UploadFileInternal metodu true dönerse,tarayıcıya işlemin başarılı olduğuna dair bir JSON objesi gönderir.
                return Json(new { success = true, message = "Dosya yüklendi." });
            else
                return Json(new { success = false, message = "Hata: Dosya boyutu (Max 10MB) veya formatı hatalı." });
        }

        /// <summary>
        /// Dosya yüklemesi için yardımcı metod
        /// </summary>
        /// <param name="file"></param>
        /// <param name="taskId"></param>
        /// <param name="userId"></param>
        /// <returns></returns>
        private bool UploadFileInternal(IFormFile file, int taskId, int userId)
        {
            // Boyut kotrolü: Maksimum 10MB sınırı
            if (file.Length > 10 * 1024 * 1024) return false;

            //  Desteklenen formatlar eğerverilen listedeki formatlar değilse işlem durdurulur
            var allowedExtensions = new[] { ".pdf", ".png", ".jpg", ".jpeg", ".docx", ".xlsx" };
            var ext = Path.GetExtension(file.FileName).ToLower(); //Dosyanın uzantısını al ve küçük harfe çevir (Örn: .jpg)
            if (!allowedExtensions.Contains(ext)) return false;   //Eğer uzantı izin verilenler listesinde yoksa işlemi reddet

            var uniqueFileName = Guid.NewGuid().ToString() + ext; //Sistemin rastgele ve benzersiz bir kimlik oluşturmasını sağlar.
            var uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads"); //_environment.WebRootPath: Projenin dışa açık olan wwwroot klasörünün yolunu bulur.
            if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder); //uploads klasörü yoksa oluşturur

            var filePath = Path.Combine(uploadsFolder, uniqueFileName);  //dosyayı kaydedeceği tam yolu oluşturur

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                file.CopyTo(stream);
            }

            var attachment = new TaskAttachment
            {
                TaskId = taskId,
                UploadedByUserId = userId,
                OriginalFileName = file.FileName,
                StoragePath = uniqueFileName,
                ContentType = file.ContentType,
                FileSize = file.Length,
                UploadDate = DateTime.Now
            };

            _context.TaskAttachments.Add(attachment);
            _context.SaveChanges();

            return true;
        }

        /// <summary>
        /// // Dosya indirme
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpGet]
        public IActionResult DownloadAttachment(int id)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var userRole = HttpContext.Session.GetString("UserRole");

            if (userId == null) return RedirectToAction("Login", "Account");

            //  Dosyalar sadece yetkili kullanıcılara açık olmalı 
            var attachment = _context.TaskAttachments.
                Include(a => a.Task). //dosya hangi görevin eki
                FirstOrDefault(a => a.Id == id);
            if (attachment == null) return NotFound();

            if (userRole != "Admin" && attachment.Task.UserId != userId)
            {
                return Unauthorized("Bu dosyaya erişim yetkiniz yok.");
            }

            //dosya yolu oluşturma
            var filePath = Path.Combine(_environment.WebRootPath, "uploads", attachment.StoragePath);

            if (!System.IO.File.Exists(filePath)) return NotFound("Dosya sunucuda bulunamadı.");

            //dosyayı okuma ve indirme
            var fileBytes = System.IO.File.ReadAllBytes(filePath);
            return File(fileBytes, attachment.ContentType, attachment.OriginalFileName); //indir komutunu verir
        }
        /// <summary>
        /// "Dosya silme
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpPost]
        public IActionResult DeleteAttachment(int id)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var userRole = HttpContext.Session.GetString("UserRole");

            var attachment = _context.TaskAttachments.
                Include(a => a.Task). //hangi görevin eki
                FirstOrDefault(a => a.Id == id); //ilgili ilk id ye göre bul
            if (attachment == null) return Json(new { success = false });

            //yetki kontrolü
            if (userRole != "Admin" && attachment.Task.UserId != userId)
            {
                return Json(new { success = false, message = "Yetkisiz işlem." });
            }
            //dosya yolu uyarsa dosyayı diskten sil (sadece vt değil idsktende dsilinmeli ki çöp dosyalar birikmesin)
            var filePath = Path.Combine(_environment.WebRootPath, "uploads", attachment.StoragePath);
            if (System.IO.File.Exists(filePath))
            {
                System.IO.File.Delete(filePath);
            }

            //veritabanından sil
            _context.TaskAttachments.Remove(attachment);
            _context.SaveChanges();

            return Json(new { success = true }); //frontend kısmına kolayca ulaşır
        }
        /// <summary>
        /// Görev durumunu günceller (0->1->2->0)
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>

        [HttpPost]
        public IActionResult StatusUpdate(int id)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var userRole = HttpContext.Session.GetString("UserRole");

            // Güncellenmek istenen görevi veritabanında ara
            var task = _context.Tasks.FirstOrDefault(t => t.Id == id);

            // Eğer görev bulunamazsa 404 Hatası döndür
            if (task == null) return NotFound();

            // 4. Yetki Kontrolü: Kişi Admin değilse VE görevin sahibi değilse işlemi reddet
            if (userRole != "Admin" && task.UserId != userId) return Unauthorized();

            // Eğer durum 'Tamamlandı' (2) ise başa dön 'Yeni' (0) yap.
            // Değilse durum değerini bir artır (0 -> 1 veya 1 -> 2).
            if (task.Status == 2)
                task.Status = 0;
            else
                task.Status++;

            // Güncellenmiş görev objesini veritabanına işaretle ve kaydet
            _context.Tasks.Update(task);
            _context.SaveChanges();

            return RedirectToAction("Index");
        }

        /// <summary>
        /// Görev silme
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpPost]
        public IActionResult Delete(int id)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var userRole = HttpContext.Session.GetString("UserRole");

            if (userId == null) return RedirectToAction("Login", "Account");

            var task = _context.Tasks
                .Include(t => t.Attachments) //ilgili görevin eklerini de getir
                .FirstOrDefault(t => t.Id == id);

            if (task == null) return NotFound(); //eğer görev bulunamazsa 404 döndür

            if (userRole != "Admin" && task.UserId != userId) return Unauthorized(); //eğer kullanıcı admin değilse ve görevin sahibi değilse yetkisiz işlem

            // Görev silindiğinde tüm ekler de diskten temizlenir
            if (task.Attachments != null && task.Attachments.Any())
            {
                foreach (var file in task.Attachments)
                {
                    //dosya yolu oluşturma
                    var filePath = Path.Combine(_environment.WebRootPath, "uploads", file.StoragePath);
                    if (System.IO.File.Exists(filePath))
                    {
                        System.IO.File.Delete(filePath);
                    }
                }
            }
            // Veritabanından görevi sil
            _context.Tasks.Remove(task);
            _context.SaveChanges();

            return RedirectToAction("Index");
        }

        /// <summary>
        /// API Endpoint:Görevleri listeleme ve filtreleme
        /// </summary>
        /// <param name="category"></param>
        /// <param name="status"></param>
        /// <param name="completed"></param>
        /// <param name="overdue"></param>
        /// <param name="upcoming"></param>
        /// <returns></returns>
        [HttpGet("api/tasks")]
        public IActionResult GetTasks(int? category, int? status, bool? completed, bool? overdue, int? upcoming)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var userRole = HttpContext.Session.GetString("UserRole");

            // Oturum Kontrolü: Kullanıcı giriş yapmamışsa yetkisiz erişim hatası döndür
            if (userId == null) return Unauthorized(new { message = "Lütfen giriş yapınız." });

            // IQueryable Başlatma: Sorguyu henüz veritabanına göndermeden hazırlamaya başla
            IQueryable<UserTask> query = _context.Tasks;

            // Rol Bazlı Filtreleme: Eğer kullanıcı Admin değilse, sadece kendi görevlerini görebilir
            if (userRole != "Admin")
            {
                query = query.Where(t => t.UserId == userId);
            }

            // Dinamik Filtreler: Gelen parametrelere göre SQL sorgusuna 'WHERE' şartları ekle
            if (category.HasValue) query = query.Where(t => t.Category == category.Value); //kullanıcı bir katgeori seçtiyse
            if (status.HasValue) query = query.Where(t => t.Status == status.Value);       //kullanıcı bir durum seçtiyse

            // Tamamlanma durumu (Status 2: Bitti) kontrolü
            if (completed.HasValue)
            {
                query = completed.Value ? query.Where(t => t.Status == 2) : query.Where(t => t.Status != 2);
            }

            // Verileri Veritabanından Çek 
            var tasks = query.ToList();

            // Gecikmiş Görev Filtresi: Tarihi geçmiş ve hala bitmemiş görevleri bul
            if (overdue.HasValue && overdue.Value)
            {
                var now = DateTime.Now;
                tasks = tasks.Where(t => t.Status != 2 && (t.DueDate.Date + t.DueTime) < now).ToList();
            }

            // Yaklaşan Görev Filtresi: Belirlenen gün sayısı (upcoming) içinde bitecek görevler
            if (upcoming.HasValue && upcoming.Value > 0)
            {
                var now = DateTime.Now;
                var limit = now.AddDays(upcoming.Value);
                tasks = tasks.Where(t => t.Status != 2 && (t.DueDate.Date + t.DueTime) >= now && (t.DueDate.Date + t.DueTime) <= limit).ToList();
            }

            //Yanıt Hazırlama, Veritabanı modelini JSON dostu bir formata çevir
            var taskResponses = tasks.Select(t =>
            {
                var deadline = t.DueDate.Date + t.DueTime; // Görevin son teslim anı (Tarih + Saat)
                var remaining = deadline - DateTime.Now; // Kalan süre

                // Mantıksal Durum Belirleme
                bool isOverdue = t.Status != 2 && remaining.TotalSeconds <= 0; // Süre geçmiş mi?
                bool isUrgent = t.Status != 2 && remaining.TotalHours > 0 && remaining.TotalHours <= 24; // Son 24 saat mi?
                bool isApproaching = t.Status != 2 && remaining.TotalHours > 24 && remaining.TotalHours <= 72; // Son 3 gün mü?

                return new
                {
                    id = t.Id,
                    title = t.Title,
                    description = t.Description,
                    category = new { id = t.Category, name = GetCategoryName(t.Category) },
                    status = new { id = t.Status, name = GetStatusName(t.Status) },
                    dueDate = t.DueDate.ToString("yyyy-MM-dd"),
                    dueTime = t.DueTime.ToString(@"hh\:mm"),
                    alert = isOverdue || isUrgent || isApproaching, // Herhangi bir uyarı var mı?
                                                                    // Alert Seviyesi: Danger (Kırmızı), Warning (Sarı), Info (Mavi)
                    alertLevel = isOverdue ? "danger" : (isUrgent ? "warning" : (isApproaching ? "info" : "none"))
                };
            }).ToList();

            return Ok(new { success = true, count = taskResponses.Count, data = taskResponses });
        }
        /// <summary>
        /// Görev istatistiklerini getirir
        /// </summary>
        /// <returns></returns>
        [HttpGet("api/tasks/stats")]
        public IActionResult GetStats()
        {
            // Kullanıcı oturum bilgilerini al
            var userId = HttpContext.Session.GetInt32("UserId");
            var userRole = HttpContext.Session.GetString("UserRole");

            //Giriş yapılmamışsa erişimi engelle
            if (userId == null) return Unauthorized();

            // Rol kontrolüne göre verileri filtrele
            IQueryable<UserTask> query = _context.Tasks;
            if (userRole != "Admin") query = query.Where(t => t.UserId == userId);

            var userTasks = query.ToList();

            // Kategori Analizi: Görevleri kategorilerine göre grupla ve her grupta kaç görev olduğunu say
            var categoryData = userTasks
                .GroupBy(t => t.Category) // Kategori ID'sine göre grupla
                .Select(g => new {
                    CategoryName = GetCategoryName(g.Key), // ID'den isim bul
                    Count = g.Count() // O kategoride kaç adet görev var?
                })
                .ToList();

            //Özet İstatistikleri Hesapla ve ViewModel olarak döndür
            return Ok(new TaskStatsViewModel
            {
                TotalTasks = userTasks.Count, // Toplam görev sayısı
                CompletedTasks = userTasks.Count(t => t.Status == 2), // Tamamlananlar
                PendingTasks = userTasks.Count(t => t.Status != 2), // Bekleyenler

                // Gecikenler: Durumu 'Bitti' olmayan ve tarihi bugünden geri olanlar
                OverdueTasks = userTasks.Count(t => t.Status != 2 && (t.DueDate.Date + t.DueTime) < DateTime.Now),

                // Grafik Verileri:
                Categories = categoryData.Select(x => x.CategoryName).ToArray(), // Grafik altındaki isimler
                CategoryCounts = categoryData.Select(x => x.Count).ToArray()    // Grafik sütun değerleri
            });
        }
        /// <summary>
        /// Dosya önizleme
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>

        [HttpGet]
        public IActionResult PreviewAttachment(int id)
        {
            // Oturum Kontrolü: Kullanıcının giriş yapıp yapmadığını doğrula
            var userId = HttpContext.Session.GetInt32("UserId");
            var userRole = HttpContext.Session.GetString("UserRole");

            if (userId == null) return RedirectToAction("Login", "Account");

            // Veri Getirme: Dosyayı ve bağlı olduğu görevi veritabanından çek
            var attachment = _context.TaskAttachments
                .Include(a => a.Task)  //hangi görevin eki
                .FirstOrDefault(a => a.Id == id);

            if (attachment == null) return NotFound("Dosya bulunamadı.");

            //Yetki Kontrolü: Sadece yönetici veya dosyanın sahibi önizleme yapabilir
            if (userRole != "Admin" && attachment.Task.UserId != userId)
            {
                return Unauthorized("Bu dosyaya erişim yetkiniz yok.");
            }

            //Dosya Yolu,Sunucudaki fiziksel konumu belirle
            var filePath = Path.Combine(_environment.WebRootPath, "uploads", attachment.StoragePath);

            //Fiziksel Kontrol: Dosya diskte gerçekten var mı?
            if (!System.IO.File.Exists(filePath))
                return NotFound("Dosya sunucuda bulunamadı.");

            // Dosya Verisini Oku
            var fileBytes = System.IO.File.ReadAllBytes(filePath);
            var ext = Path.GetExtension(attachment.OriginalFileName).ToLower();

            // PDF
            if (ext == ".pdf")
            {
                return File(fileBytes, "application/pdf");
            }
            // Image
            else if (ext == ".png" || ext == ".jpg" || ext == ".jpeg")
            {
                return File(fileBytes, attachment.ContentType);
            }
            // Word
            else if (ext == ".doc" || ext == ".docx")
            {
                return View("PreviewAttachment", new PreviewViewModel
                {
                    FileName = attachment.OriginalFileName,
                    FileType = "Word Document",
                    FileSize = attachment.FileSize,
                    Message = "Word dosyaları tarayıcıda önizlenemez. Lütfen indiriniz.",
                    DownloadUrl = Url.Action("DownloadAttachment", new { id = attachment.Id })
                });
            }
            // Excel
            else if (ext == ".xls" || ext == ".xlsx")
            {
                return View("PreviewAttachment", new PreviewViewModel
                {
                    FileName = attachment.OriginalFileName,
                    FileType = "Excel Spreadsheet",
                    FileSize = attachment.FileSize,
                    Message = "Excel dosyaları tarayıcıda önizlenemez. Lütfen indiriniz.",
                    DownloadUrl = Url.Action("DownloadAttachment", new { id = attachment.Id }) //controllerdaki metoda ulaş
                });
            }
            // Others
            else
            {
                return File(fileBytes, attachment.ContentType, attachment.OriginalFileName);
            }
        }

        private string GetCategoryName(int id) => id switch { 1 => "Work", 2 => "Personal", 3 => "Other", _ => "Unknown" };
        private string GetStatusName(int id) => id switch { 0 => "Not Started", 1 => "In Progress", 2 => "Completed", _ => "Unknown" };
    }
}
using NUnit.Framework;
using OpenQA.Selenium;
using OpenQA.Selenium.Edge;
using OpenQA.Selenium.Support.UI;
using System.Diagnostics;
using System.Net.Sockets;
using System.Text.RegularExpressions;

namespace TheaterRehearsal.UITests
{
    [TestFixture]
    public class TheaterRehearsalUiTests
    {
        private const string BaseUrl = "https://localhost:7205";

        private static Process? _serverProcess;
        [OneTimeSetUp]
        public void GlobalSetUp()
        {
            if (IsPortOpen("localhost", 7205))
            {
                return;
            }

            string webProjectDir = FindWebProjectDirectory();
            var startInfo = new ProcessStartInfo
            {
                FileName = "dotnet",
                Arguments = "run --launch-profile https",
                WorkingDirectory = webProjectDir,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            _serverProcess = Process.Start(startInfo);

            DateTime deadline = DateTime.UtcNow.AddSeconds(25);
            while (!IsPortOpen("localhost", 7205) && DateTime.UtcNow < deadline)
            {
                Task.Delay(250).GetAwaiter().GetResult();
            }

            if (!IsPortOpen("localhost", 7205))
            {
                throw new InvalidOperationException(
                    $"Не вдалося запустити вебсервер на {BaseUrl}. Перевірте збірку основного проєкту TheaterRehearsal.");
            }
        }

        [OneTimeTearDown]
        public void GlobalTearDown()
        {
            if (_serverProcess != null && !_serverProcess.HasExited)
            {
                _serverProcess.Kill(entireProcessTree: true);
                _serverProcess.Dispose();
                _serverProcess = null;
            }
        }

        private static bool IsPortOpen(string host, int port)
        {
            try
            {
                using var client = new TcpClient();
                IAsyncResult result = client.BeginConnect(host, port, null, null);
                bool connected = result.AsyncWaitHandle.WaitOne(TimeSpan.FromMilliseconds(300));
                if (connected)
                {
                    client.EndConnect(result);
                    return true;
                }
                return false;
            }
            catch
            {
                return false;
            }
        }

        private static string FindWebProjectDirectory()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null)
            {
                string candidate = Path.Combine(dir.FullName, "TheaterRehearsal");
                if (File.Exists(Path.Combine(candidate, "TheaterRehearsal.csproj")))
                {
                    return candidate;
                }
                dir = dir.Parent;
            }
            throw new DirectoryNotFoundException("Не знайдено папку основного проєкту TheaterRehearsal.");
        }
        private IWebDriver? _driver;
        private WebDriverWait _wait = null!;
        private string _uid = string.Empty;

        [SetUp]
        public void SetUp()
        {
            var options = new EdgeOptions
            {
                AcceptInsecureCertificates = true
            };
            options.AddArgument("--start-maximized");

            _driver = new EdgeDriver(options);
            _wait = new WebDriverWait(_driver, TimeSpan.FromSeconds(10));

            _uid = Guid.NewGuid().ToString("N")[..6];
        }

        [TearDown]
        public void TearDown()
        {
            if (_driver != null)
            {
                _driver.Quit();
                _driver.Dispose();
                _driver = null;
            }
        }


        private IWebElement WaitVisible(By locator)
        {
            return _wait.Until(d =>
            {
                try
                {
                    var el = d.FindElement(locator);
                    return el.Displayed ? el : null;
                }
                catch (NoSuchElementException)
                {
                    return null;
                }
                catch (StaleElementReferenceException)
                {
                    return null;
                }
            })!;
        }

        private IWebElement WaitClickable(By locator)
        {
            return _wait.Until(d =>
            {
                try
                {
                    var el = d.FindElement(locator);
                    return (el.Displayed && el.Enabled) ? el : null;
                }
                catch (NoSuchElementException)
                {
                    return null;
                }
                catch (StaleElementReferenceException)
                {
                    return null;
                }
            })!;
        }

        private IAlert WaitAlert()
        {
            return _wait.Until(d =>
            {
                try
                {
                    return d.SwitchTo().Alert();
                }
                catch (NoAlertPresentException)
                {
                    return null;
                }
            })!;
        }

        private DateTime GetUniqueFutureDate()
        {
            return DateTime.Today.AddDays(30 + Random.Shared.Next(1, 300));
        }

        private void SetDateTimeLocal(By locator, DateTime value)
        {
            var element = WaitVisible(locator);
            string formatted = value.ToString("yyyy-MM-ddTHH:mm");
            ((IJavaScriptExecutor)_driver!).ExecuteScript(
                "arguments[0].value = arguments[1]; arguments[0].dispatchEvent(new Event('change'));",
                element,
                formatted);
        }

        private void SetDateInput(By locator, DateTime value)
        {
            var element = WaitVisible(locator);
            string formatted = value.ToString("yyyy-MM-dd");
            ((IJavaScriptExecutor)_driver!).ExecuteScript(
                "arguments[0].value = arguments[1]; arguments[0].dispatchEvent(new Event('change'));",
                element,
                formatted);
        }

        private string CreateActorViaUi(string surname, string name, string role, bool isActive = true)
        {
            _driver!.Navigate().GoToUrl($"{BaseUrl}/Actors/Create");
            WaitVisible(By.Id("Surname")).SendKeys(surname);
            _driver.FindElement(By.Id("Name")).SendKeys(name);
            _driver.FindElement(By.Id("Role")).SendKeys(role);

            var checkbox = _driver.FindElement(By.Id("IsActive"));
            if (checkbox.Selected != isActive)
            {
                checkbox.Click();
            }

            _driver.FindElement(By.CssSelector("button[type='submit']")).Click();
            _wait.Until(d => !d.Url.Contains("/Create", StringComparison.OrdinalIgnoreCase));
            WaitVisible(By.CssSelector(".alert-success"));

            return $"{surname} {name}";
        }

        private string CreateDirectorViaUi(string surname, string name, string email, string phone)
        {
            _driver!.Navigate().GoToUrl($"{BaseUrl}/Directors/Create");
            WaitVisible(By.Id("Surname")).SendKeys(surname);
            _driver.FindElement(By.Id("Name")).SendKeys(name);
            _driver.FindElement(By.Id("Email")).SendKeys(email);
            _driver.FindElement(By.Id("PhoneNumber")).SendKeys(phone);

            _driver.FindElement(By.CssSelector("button[type='submit']")).Click();
            _wait.Until(d => !d.Url.Contains("/Create", StringComparison.OrdinalIgnoreCase));
            WaitVisible(By.CssSelector(".alert-success"));

            return $"{surname} {name}";
        }

        private void CreateUnavailabilityViaUi(string targetType, string personFullName, DateTime start, DateTime end, string reason)
        {
            _driver!.Navigate().GoToUrl($"{BaseUrl}/Unavailability/Create");
            var targetSelect = new SelectElement(WaitVisible(By.Id("TargetType")));
            targetSelect.SelectByValue(targetType);

            if (targetType == "Director")
            {
                var directorSelect = new SelectElement(WaitVisible(By.Id("DirectorId")));
                directorSelect.SelectByText(personFullName);
            }
            else
            {
                var actorSelect = new SelectElement(WaitVisible(By.Id("ActorId")));
                var option = actorSelect.Options.First(o => o.Text.StartsWith(personFullName));
                actorSelect.SelectByValue(option.GetAttribute("value")!);
            }

            SetDateTimeLocal(By.Id("StartTime"), start);
            SetDateTimeLocal(By.Id("EndTime"), end);
            _driver.FindElement(By.Id("Reason")).SendKeys(reason);

            _driver.FindElement(By.CssSelector("button[type='submit']")).Click();
            _wait.Until(d => !d.Url.Contains("/Create", StringComparison.OrdinalIgnoreCase));
            WaitVisible(By.CssSelector(".alert-success"));
        }

        private void CheckActorCheckboxByName(string actorFullName)
        {
            var label = WaitVisible(
                By.XPath($"//label[contains(@class,'form-check-label') and contains(., '{actorFullName}')]"));
            string checkboxId = label.GetAttribute("for")!;
            var checkbox = _driver!.FindElement(By.Id(checkboxId));

            if (!checkbox.Selected)
            {
                ScrollAndClick(checkbox);
            }
        }
        private void ScrollAndClick(By locator)
        {
            var element = WaitClickable(locator);
            ScrollAndClick(element);
        }

        [Test]
        public void Test01_NavigationMenu_AllPagesLoadSuccessfully()
        {
            _driver!.Navigate().GoToUrl(BaseUrl);

            var menuExpectations = new Dictionary<string, string>
            {
                { "Призначити репетицію", "Призначення репетиції" },
                { "Матриця зайнятості", "Матриця зайнятості" },
                { "Графік недоступності", "Періоди недоступності" },
                { "Актори", "Акторський склад" },
                { "Режисери", "Режисерський склад" },
                { "Розклад репетицій", "Розклад репетицій" }
            };

            foreach (var item in menuExpectations)
            {
                var link = WaitClickable(By.LinkText(item.Key));
                link.Click();

                var heading = WaitVisible(By.TagName("h2"));
                Assert.That(heading.Text, Does.Contain(item.Value));
            }
        }

        [Test]
        public void Test02_Actors_CreateNewActiveActor_AppearsInListWithSuccessAlert()
        {
            string surname = $"Тестенко_{_uid}";
            string name = "Олег";
            string role = "Провідний актор драми";

            _driver!.Navigate().GoToUrl($"{BaseUrl}/Actors");
            WaitClickable(By.LinkText("+ Додати актора")).Click();

            WaitVisible(By.Id("Surname")).SendKeys(surname);
            _driver.FindElement(By.Id("Name")).SendKeys(name);
            _driver.FindElement(By.Id("Role")).SendKeys(role);
            _driver.FindElement(By.CssSelector("button[type='submit']")).Click();

            var alert = WaitVisible(By.CssSelector(".alert-success"));
            Assert.That(alert.Text, Does.Contain("Актора успішно додано"));

            var actorRow = WaitVisible(By.XPath($"//tr[td[contains(., '{surname} {name}')]]"));
            Assert.That(actorRow.Text, Does.Contain(role));
            Assert.That(actorRow.Text, Does.Contain("Активний"));
        }

        [Test]
        public void Test03_Actors_SubmitEmptyForm_ShowsValidationErrors()
        {
            _driver!.Navigate().GoToUrl($"{BaseUrl}/Actors/Create");

            var submitBtn = WaitClickable(By.CssSelector("button[type='submit']"));
            submitBtn.Click();

            var validationSpans = _wait.Until(d =>
            {
                var spans = d.FindElements(By.CssSelector("span.text-danger"))
                    .Where(s => !string.IsNullOrWhiteSpace(s.Text))
                    .ToList();
                return spans.Count >= 3 ? spans : null;
            });

            Assert.That(_driver.Url, Does.Contain("/Actors/Create"));
            Assert.That(validationSpans!.Select(s => s.Text), Has.Some.Contains("Ім'я актора є обов'язковим"));
            Assert.That(validationSpans.Select(s => s.Text), Has.Some.Contains("обов'язковим"));
        }

        [Test]
        public void Test04_Directors_CreateAndEditDirector_UpdatesTableData()
        {
            string surname = $"Тестенко_{_uid}";
            string directorFullName = CreateDirectorViaUi(surname, "Олег", $"dir_{_uid}@theater.ua", "0671112233");

            _driver!.Navigate().GoToUrl($"{BaseUrl}/Directors");

            var editLink = WaitClickable(
                By.XPath($"//tr[td[contains(., '{surname}')]]//a[contains(text(), 'Редагувати')]"));
            ScrollAndClick(editLink);

            var phoneInput = WaitVisible(By.Id("PhoneNumber"));
            phoneInput.Clear();
            phoneInput.SendKeys("0998887766");

            ScrollAndClick(By.CssSelector("button[type='submit']"));

            var successAlert = WaitVisible(By.CssSelector(".alert-success"));
            Assert.That(successAlert.Text, Does.Contain("оновлено"));

            var updatedRow = WaitVisible(By.XPath($"//tr[td[contains(., '{directorFullName}')]]"));
            Assert.That(updatedRow.Text, Does.Contain("0998887766"));
        }

        [Test]
        public void Test05_Rehearsals_FilterByDirectorAndReset_UpdatesScheduleTable()
        {
            string directorName = CreateDirectorViaUi($"ФільтрРеж_{_uid}", "Ігор", $"f_{_uid}@theater.ua", "0501234567");
            string actorName = CreateActorViaUi($"ФільтрАкт_{_uid}", "Анна", "Солістка");
            DateTime date = GetUniqueFutureDate();
            string title = $"Сцена фільтрації {_uid}";

            _driver!.Navigate().GoToUrl($"{BaseUrl}/Rehearsals/Create");
            WaitVisible(By.Id("Title")).SendKeys(title);
            new SelectElement(_driver.FindElement(By.Id("DirectorId"))).SelectByText(directorName);
            SetDateTimeLocal(By.Id("StartTime"), date.AddHours(10));
            SetDateTimeLocal(By.Id("EndTime"), date.AddHours(12));
            CheckActorCheckboxByName(actorName);

            var saveBtn = WaitClickable(By.CssSelector("button[value='save']"));
            ((IJavaScriptExecutor)_driver).ExecuteScript(
                "arguments[0].scrollIntoView({block: 'center'});", saveBtn);
            saveBtn.Click();

            _wait.Until(d =>
            {
                if (!d.Url.Contains("/Create", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }

                var errorAlert = d.FindElements(By.CssSelector(".alert-danger"))
                    .FirstOrDefault(e => e.Displayed && !string.IsNullOrWhiteSpace(e.Text));
                if (errorAlert != null)
                {
                    throw new AssertionException($"Помилка при збереженні репетиції: {errorAlert.Text}");
                }

                return false;
            });

            WaitVisible(By.CssSelector(".alert-success"));

            var filterSelect = new SelectElement(WaitVisible(By.Name("directorId")));
            filterSelect.SelectByText(directorName);
            _driver.FindElement(By.XPath("//button[contains(text(), 'Фільтрувати')]")).Click();

            var rows = _wait.Until(d =>
            {
                var list = d.FindElements(By.CssSelector("table tbody tr"));
                return list.Count == 1 ? list : null;
            });
            Assert.That(rows![0].Text, Does.Contain(title));

            _driver.FindElement(By.LinkText("Скинути")).Click();
            _wait.Until(d => Regex.IsMatch(d.Url, @"/Rehearsals(\?.*)?$"));
            Assert.That(_driver.FindElement(By.TagName("h2")).Text, Does.Contain("Розклад репетицій"));
        }

        [Test]
        public void Test06_AvailabilityMatrix_SelectFutureDate_DisplaysLegendAndGrid()
        {
            string actorName = CreateActorViaUi($"МатрицяАкт_{_uid}", "Денис", "Герой");
            DateTime targetDate = GetUniqueFutureDate();

            _driver!.Navigate().GoToUrl($"{BaseUrl}/Rehearsals/Matrix");
            SetDateInput(By.Name("date"), targetDate);
            _driver.FindElement(By.XPath("//button[contains(text(), 'Показати')]")).Click();

            var heading = WaitVisible(By.TagName("h2"));
            Assert.That(heading.Text, Does.Contain(targetDate.ToString("dd.MM.yyyy")));

            string pageSource = _driver.PageSource;
            Assert.That(pageSource, Does.Contain("Вільний"));
            Assert.That(pageSource, Does.Contain("Репетиція"));
            Assert.That(pageSource, Does.Contain("Недоступний"));

            var headers = _driver.FindElements(By.CssSelector("table thead th")).Select(th => th.Text).ToList();
            Assert.That(headers, Does.Contain("09:00"));
            Assert.That(headers, Does.Contain("20:00"));

            var actorRow = WaitVisible(By.XPath($"//tr[td[contains(., '{actorName}')]]"));
            Assert.That(actorRow.Text, Does.Contain("✓"));
        }

        private void ScrollAndClick(IWebElement element)
        {
            ((IJavaScriptExecutor)_driver!).ExecuteScript(
                "arguments[0].scrollIntoView({behavior: 'instant', block: 'center'});", element);

            try
            {
                element.Click();
            }
            catch (ElementClickInterceptedException)
            {
                ((IJavaScriptExecutor)_driver).ExecuteScript("arguments[0].click();", element);
            }
        }

        [Test]
        public void Test07_Complex_DirectorConflict_BlocksThenSucceedsAfterTimeChange()
        {
            string directorName = CreateDirectorViaUi($"КонфліктРеж_{_uid}", "Богдан", $"c_{_uid}@theater.ua", "0631112233");
            string actorName = CreateActorViaUi($"КонфліктАкт_{_uid}", "Софія", "Прима");
            DateTime date = GetUniqueFutureDate();

            CreateUnavailabilityViaUi("Director", directorName, date.AddHours(10), date.AddHours(12), "Худрада театру");

            _driver!.Navigate().GoToUrl($"{BaseUrl}/Rehearsals/Create");
            WaitVisible(By.Id("Title")).SendKeys($"Прогін конфлікту {_uid}");
            new SelectElement(_driver.FindElement(By.Id("DirectorId"))).SelectByText(directorName);
            SetDateTimeLocal(By.Id("StartTime"), date.AddHours(10).AddMinutes(30));
            SetDateTimeLocal(By.Id("EndTime"), date.AddHours(11).AddMinutes(30));
            CheckActorCheckboxByName(actorName);
            ScrollAndClick(By.CssSelector("button[value='save']"));

            var errorBox = WaitVisible(By.CssSelector(".alert-danger"));
            Assert.That(errorBox.Text, Does.Contain("недоступний"));
            Assert.That(errorBox.Text, Does.Contain("Худрада театру"));

            SetDateTimeLocal(By.Id("StartTime"), date.AddHours(13));
            SetDateTimeLocal(By.Id("EndTime"), date.AddHours(14).AddMinutes(30));
            CheckActorCheckboxByName(actorName);
            ScrollAndClick(By.CssSelector("button[value='save']"));

            var successAlert = WaitVisible(By.CssSelector(".alert-success"));
            Assert.That(successAlert.Text, Does.Contain($"Прогін конфлікту {_uid}"));
        }

        [Test]
        public void Test08_Complex_AutoSuggestOptimalSlots_AppliesSlotAndBooks()
        {
            string directorName = CreateDirectorViaUi($"АвтоРеж_{_uid}", "Тарас", $"auto_{_uid}@theater.ua", "0675554433");
            string actor1 = CreateActorViaUi($"АвтоАкт1_{_uid}", "Іван", "Роль 1");
            string actor2 = CreateActorViaUi($"АвтоАкт2_{_uid}", "Ольга", "Роль 2");
            string actor3 = CreateActorViaUi($"АвтоАкт3_{_uid}", "Петро", "Роль 3");
            DateTime date = GetUniqueFutureDate();

            CreateUnavailabilityViaUi("Actor", actor3, date.AddHours(9), date.AddHours(13), "Озвучування");

            _driver!.Navigate().GoToUrl($"{BaseUrl}/Rehearsals/Create");
            WaitVisible(By.Id("Title")).SendKeys($"Автопідбір {_uid}");
            new SelectElement(_driver.FindElement(By.Id("DirectorId"))).SelectByText(directorName);
            SetDateTimeLocal(By.Id("StartTime"), date.AddHours(9));
            SetDateTimeLocal(By.Id("EndTime"), date.AddHours(11));

            var durationInput = _driver.FindElement(By.Id("DurationMinutes"));
            durationInput.Clear();
            durationInput.SendKeys("120");

            CheckActorCheckboxByName(actor1);
            CheckActorCheckboxByName(actor2);
            CheckActorCheckboxByName(actor3);

            ScrollAndClick(By.CssSelector("button[value='suggest']"));

            var topSlotRow = WaitVisible(By.CssSelector(".card.border-info tbody tr:first-child"));
            Assert.That(topSlotRow.Text, Does.Contain("3 із 3"));
            Assert.That(topSlotRow.Text, Does.Contain("Усі вільні"));

            var applyBtn = topSlotRow.FindElement(By.XPath(".//button[contains(text(), 'Підставити час')]"));
            ScrollAndClick(applyBtn);
            ScrollAndClick(By.CssSelector("button[value='save']"));

            var successAlert = WaitVisible(By.CssSelector(".alert-success"));
            Assert.That(successAlert.Text, Does.Contain($"Автопідбір {_uid}"));

            var rehearsalRow = WaitVisible(By.XPath($"//tr[td[contains(., 'Автопідбір {_uid}')]]"));
            Assert.That(rehearsalRow.Text, Does.Contain(actor1));
            Assert.That(rehearsalRow.Text, Does.Contain(actor2));
            Assert.That(rehearsalRow.Text, Does.Contain(actor3));
        }

        [Test]
        public void Test09_Complex_MajorityVsQuorumRule_FailsOn50PercentThenSucceeds()
        {
            string directorName = CreateDirectorViaUi($"КворумРеж_{_uid}", "Олена", $"q_{_uid}@theater.ua", "0931112233");
            string actor1 = CreateActorViaUi($"КворумАкт1_{_uid}", "Максим", "Роль А");
            string actor2 = CreateActorViaUi($"КворумАкт2_{_uid}", "Наталія", "Роль Б");
            string actor3 = CreateActorViaUi($"КворумАкт3_{_uid}", "Андрій", "Роль В");
            string actor4 = CreateActorViaUi($"КворумАкт4_{_uid}", "Марія", "Роль Г");
            DateTime date = GetUniqueFutureDate();

            CreateUnavailabilityViaUi("Actor", actor3, date.AddHours(14), date.AddHours(16), "Гастролі");
            CreateUnavailabilityViaUi("Actor", actor4, date.AddHours(14), date.AddHours(16), "Гастролі");

            _driver!.Navigate().GoToUrl($"{BaseUrl}/Rehearsals/Create");
            WaitVisible(By.Id("Title")).SendKeys($"Сцена кворуму {_uid}");
            new SelectElement(_driver.FindElement(By.Id("DirectorId"))).SelectByText(directorName);
            SetDateTimeLocal(By.Id("StartTime"), date.AddHours(14));
            SetDateTimeLocal(By.Id("EndTime"), date.AddHours(16));
            new SelectElement(_driver.FindElement(By.Id("SchedulingMode"))).SelectByValue("0");

            CheckActorCheckboxByName(actor1);
            CheckActorCheckboxByName(actor2);
            CheckActorCheckboxByName(actor3);
            CheckActorCheckboxByName(actor4);

            ScrollAndClick(By.CssSelector("button[value='save']"));

            var errorBox = WaitVisible(By.CssSelector(".alert-danger"));
            Assert.That(errorBox.Text, Does.Contain("правила більшості (> 50%)"));
            Assert.That(errorBox.Text, Does.Contain("2 із 4"));

            new SelectElement(_driver.FindElement(By.Id("SchedulingMode"))).SelectByValue("1");
            var quorumInput = _driver.FindElement(By.Id("MinQuorum"));
            quorumInput.Clear();
            quorumInput.SendKeys("2");

            CheckActorCheckboxByName(actor1);
            CheckActorCheckboxByName(actor2);
            CheckActorCheckboxByName(actor3);
            CheckActorCheckboxByName(actor4);

            ScrollAndClick(By.CssSelector("button[value='save']"));

            var successAlert = WaitVisible(By.CssSelector(".alert-success"));
            Assert.That(successAlert.Text, Does.Contain($"Сцена кворуму {_uid}"));
        }

        [Test]
        public void Test10_Complex_EndToEndMatrixSync_BooksVerifiesBusyAndCancels()
        {
            string directorName = CreateDirectorViaUi($"СинхроРеж_{_uid}", "Сергій", $"sync_{_uid}@theater.ua", "0971112233");
            string actorName = CreateActorViaUi($"СинхроАкт_{_uid}", "Катерина", "Головна роль");
            DateTime date = GetUniqueFutureDate();
            string title = $"Синхронізація {_uid}";

            _driver!.Navigate().GoToUrl($"{BaseUrl}/Rehearsals/Create");
            WaitVisible(By.Id("Title")).SendKeys(title);
            new SelectElement(_driver.FindElement(By.Id("DirectorId"))).SelectByText(directorName);
            SetDateTimeLocal(By.Id("StartTime"), date.AddHours(11));
            SetDateTimeLocal(By.Id("EndTime"), date.AddHours(13));
            CheckActorCheckboxByName(actorName);
            ScrollAndClick(By.CssSelector("button[value='save']"));
            WaitVisible(By.CssSelector(".alert-success"));

            _driver.Navigate().GoToUrl($"{BaseUrl}/Rehearsals/Matrix?date={date:yyyy-MM-dd}");
            var actorRow = WaitVisible(By.XPath($"//tr[td[contains(., '{actorName}')]]"));
            var cells = actorRow.FindElements(By.TagName("td"));

            Assert.That(cells[3].Text, Is.EqualTo("✓"));
            Assert.That(cells[4].Text, Is.EqualTo("Реп."));
            Assert.That(cells[4].GetAttribute("title"), Is.EqualTo(title));
            Assert.That(cells[5].Text, Is.EqualTo("Реп."));
            Assert.That(cells[6].Text, Is.EqualTo("✓"));

            _driver.Navigate().GoToUrl($"{BaseUrl}/Rehearsals");
            var cancelBtn = WaitClickable(
                By.XPath($"//tr[td[contains(., '{title}')]]//button[contains(text(), 'Скасувати')]"));
            ScrollAndClick(cancelBtn);

            IAlert confirmAlert = WaitAlert();
            confirmAlert.Accept();

            var cancelSuccess = WaitVisible(By.CssSelector(".alert-success"));
            Assert.That(cancelSuccess.Text, Does.Contain("Репетицію скасовано"));

            _driver.Navigate().GoToUrl($"{BaseUrl}/Rehearsals/Matrix?date={date:yyyy-MM-dd}");
            var updatedActorRow = WaitVisible(By.XPath($"//tr[td[contains(., '{actorName}')]]"));
            var updatedCells = updatedActorRow.FindElements(By.TagName("td"));

            Assert.That(updatedCells[4].Text, Is.EqualTo("✓"));
            Assert.That(updatedCells[5].Text, Is.EqualTo("✓"));
        }
    }
}
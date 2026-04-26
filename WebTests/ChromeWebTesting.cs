using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;
using Xunit;
using Infrastructure.Data;
using Infrastructure.Entities;
using System.Configuration;
using Microsoft.AspNetCore.Builder;

namespace WebTests;

public class ChromeWebTesting : IDisposable
{
    private readonly CinemaDbContext _db;
    private readonly IWebDriver _driver;
    private readonly WebDriverWait _wait;

    private readonly string _baseUrl = "https://localhost:7202";

    private readonly int _testMovieId = 23;

    public ChromeWebTesting()
    {
        string ConnectionStrings = "Server=(localdb)\\mssqllocaldb;Database=CinemaWebApplicationDb;Trusted_Connection=True;MultipleActiveResultSets=true";
        
        var options = new DbContextOptionsBuilder<CinemaDbContext>()
            .UseSqlServer(ConnectionStrings)
            .Options;

        _db = new CinemaDbContext(options);

        _driver = new ChromeDriver();
        _driver.Manage().Timeouts().ImplicitWait = TimeSpan.FromSeconds(5);
        _wait = new WebDriverWait(_driver, TimeSpan.FromSeconds(10));

        _driver.Manage().Window.Maximize();
    }

    [Fact]
    public void MovieDetails_ShouldDisplayCorrectTitle_WhenNavigatingFromAfisha()
    {
        _driver.Navigate().GoToUrl($"{_baseUrl}");

        var firstMovieCard = _driver.FindElement(By.CssSelector("#tab-now .movie-card-link"));

        var expectedTitle = _driver.FindElement(By.CssSelector(".poster-title")).Text;
        
        firstMovieCard.Click();

        var detailsTitleElement = _wait.Until(d => d.FindElement(By.CssSelector(".movie-details-title")));

        var actualTitle = detailsTitleElement.Text;

        Assert.Contains(expectedTitle, actualTitle);
    }

    [Fact]
    public void SavedMovies_ShouldDisplaySavedMovie()
    {
        CleanupTestData();

        LoginToApplication("superadmin", "SuperAdmin123@");

        _driver.Navigate().GoToUrl($"{_baseUrl}/Movies/{_testMovieId}");

        var titleOnDetailsPage = _wait.Until(d => d.FindElement(By.CssSelector(".movie-details-title"))).Text;

        var saveButton = _wait.Until(d => d.FindElement(By.CssSelector("button.btn-save:not(.btn-saved)")));
        saveButton.Click();

        _wait.Until(d => d.FindElements(By.CssSelector("button.btn-saved")).Count > 0);

        _driver.Navigate().GoToUrl($"{_baseUrl}/saved/my");

        var savedMovieTitleElements = _wait.Until(d => d.FindElements(By.CssSelector(".card-body .fw-bold")));
        var savedMovieTitles = savedMovieTitleElements.Select(e => e.Text).ToList();

        Assert.Contains(titleOnDetailsPage, savedMovieTitles);
    }

    [Fact]
    public void SearchMovie_ByTitle_ShouldReturnCorrectResult()
    {
        LoginToApplication("superadmin", "SuperAdmin123@");

        string searchKeyword = "Проєкт «Аве Марія»";

        _driver.Navigate().GoToUrl($"{_baseUrl}/admin/movies");

        var searchInput = _wait.Until(d => d.FindElement(By.Id("search-movieTitle")));
        searchInput.Clear();
        searchInput.SendKeys(searchKeyword);

        var searchButton = _driver.FindElement(By.Id("search-btn"));
        searchButton.Click();

        _wait.Until(d => d.Url.Contains("search="));

        var searchResults = _driver.FindElements(By.CssSelector("span#movie-card-title"));

        Assert.True(searchResults.Count > 0, "Пошук не повернув жодного фільму.");

        var resultTitles = searchResults.Select(e => e.Text).ToList();

        bool isFound = resultTitles.Any(title => title.Contains(searchKeyword, StringComparison.OrdinalIgnoreCase));
        
        Assert.True(isFound, $"У результатах не знайдено фільму з назвою '{searchKeyword}'.");
    }

    private void CleanupTestData()
    {
        _db.SavedMovies
            .Where(sm => sm.MovieId == _testMovieId)
            .ExecuteDelete();
    }

    public void Dispose()
    {
        CleanupTestData();

        _driver.Quit();
        _driver.Dispose();
        _db.Dispose();
    }

    private void LoginToApplication(string email, string password)
    {
        _driver.Navigate().GoToUrl($"{_baseUrl}/Account/Login");

        var emailInput = _wait.Until(d => d.FindElement(By.Id("Username")));
        var passwordInput = _driver.FindElement(By.Id("Password"));
        var loginButton = _driver.FindElement(By.Id("login-btn"));


        emailInput.Clear();
        emailInput.SendKeys(email);
        passwordInput.Clear();
        passwordInput.SendKeys(password);

        loginButton.Click();

        _wait.Until(d => !d.Url.Contains("Login"));
    }
}

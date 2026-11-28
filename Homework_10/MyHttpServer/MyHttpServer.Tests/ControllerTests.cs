using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Net;
using MyHttpServer.Contollers;
using MyHttpServer.Controllers;

namespace MyHttpServer.Tests;

[TestClass]
public class ControllerTests
{
    [TestMethod]
    public void AuthController_Get()
    {
        var controller = new AuthController();
        var result = controller.Login();
        Assert.IsTrue(result.Length > 0);
    }

    [DataTestMethod]
    [DataRow("admin", "123")]
    [DataRow("", "")]
    [DataRow("user@mail.ru", "password")]
    public async Task AuthController_Post_RejectsInvalidCredentials(string login, string pass)
    {
        var controller = new AuthController();
        var result = controller.Login(login, pass);
        var context = await TestHelpers.CreateContext();
        result.Execute(context);
        Assert.AreEqual((int)HttpStatusCode.Unauthorized, context.Response.StatusCode);
        Assert.AreEqual(0, context.Response.Cookies.Count);
    }

    [DataTestMethod]
    [DataRow("")]
    [DataRow("invalid-email")]
    public async Task HomeworkController_MissingFile(string to)
    {
        var controller = new HomeworkController();
        var result = await controller.Send(to);
        Assert.IsTrue(result.Contains("Файл не найден") || result.Contains("Ошибка"));
    }
}

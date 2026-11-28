using Microsoft.VisualStudio.TestTools.UnitTesting;
using MyHttpServer.Framework.HttpResponse;
using System.Text;

namespace MyHttpServer.Tests;

[TestClass]
public class ResponseTests
{
    [DataTestMethod]
    [DataRow("<h1>Hello</h1>")]
    [DataRow("")]
    [DataRow("Просто текст")]
    public async Task HtmlResult_ReturnsString(string html)
    {
        var context = await TestHelpers.CreateContext();
        var result = new HtmlResult(html);
        byte[] bytes = result.Execute(context);
        
        Assert.AreEqual("text/html; charset=utf-8", context.Response.ContentType);
        Assert.AreEqual(html, Encoding.UTF8.GetString(bytes));
    }

    [TestMethod]
    public async Task JsonResult_ReturnsJson()
    {
        var context = await TestHelpers.CreateContext();
        var result = new JsonResult(new { Name = "Ivan" });
        byte[] bytes = result.Execute(context);
        Assert.AreEqual("application/json; charset=utf-8", context.Response.ContentType);
        
        Assert.IsTrue(Encoding.UTF8.GetString(bytes) == "{\"Name\":\"Ivan\"}");
    }
}

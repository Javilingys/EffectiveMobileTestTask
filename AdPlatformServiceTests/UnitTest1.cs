using EffectiveMobile.Core.Services;
using System.Text;

namespace AdPlatformServiceTests;

public class UnitTest1
{
    [Fact]
    public async Task Finds_By_Prefix_Chain()
    {
        var svc = new AdPlatformService();

        var text = """
        Яндекс.Директ:/ru
        Ревдинский рабочий:/ru/svrd/revda,/ru/svrd/pervik
        Газета уральских москвичей:/ru/msk,/ru/permobl,/ru/chelobl
        Крутая реклама:/ru/svrd
        """;

        await svc.LoadAsync(new MemoryStream(Encoding.UTF8.GetBytes(text)));

        var ru = svc.Find("/ru").OrderBy(x => x).ToArray();
        Assert.Single(ru);
        Assert.Equal("Яндекс.Директ", ru[0]);

        var svrd = svc.Find("/ru/svrd").OrderBy(x => x).ToArray();
        Assert.Equal(new[] { "Крутая реклама", "Яндекс.Директ" }, svrd);

        var revda = svc.Find("/ru/svrd/revda").OrderBy(x => x).ToArray();
        Assert.Equal(new[] { "Крутая реклама", "Ревдинский рабочий", "Яндекс.Директ" }, revda);

        var msk = svc.Find("/ru/msk").OrderBy(x => x).ToArray();
        Assert.Equal(new[] { "Газета уральских москвичей", "Яндекс.Директ" }, msk);
    }

    [Fact]
    public async Task Ignores_Invalid_Lines_And_Normalizes()
    {
        var svc = new AdPlatformService();

        var text = """
        # Комментарий
        :
        BadLineNoColon
        Пустые локации:    , ,  ,,,
        Site1:ru////svrd///revda/
        Site2:/ru/svrd
        """;

        await svc.LoadAsync(new MemoryStream(Encoding.UTF8.GetBytes(text)));

        var res = svc.Find("ru/svrd/revda").OrderBy(x => x).ToArray();
        Assert.Equal(new[] { "Site1", "Site2" }, res);
    }
}
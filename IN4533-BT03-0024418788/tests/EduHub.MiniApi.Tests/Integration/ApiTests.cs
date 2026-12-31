using System.Net;
using System.Net.Http.Json;
using EduHub.MiniApi.Tests.Support;

namespace EduHub.MiniApi.Tests.Integration;

/// <summary>3.2: integration tests through HTTP with ApiFactory (no real PostgreSQL or Redis).</summary>
public class ApiTests
{
    // TODO(bt03-3.2): write tests that create their own ApiFactory (await using var factory = new ApiFactory();)
    //   and an HttpClient (factory.CreateClient()), then check:
    //   1. GET /api/v1/courses twice: the first response has X-Cache: MISS, the second X-Cache: HIT,
    //      and factory.Repository.CoursesQueryCount == 1
    //   2. after a successful POST, the next GET is a MISS again
    //   3. preflight OPTIONS from http://localhost:5173 returns Access-Control-Allow-Origin;
    //      from another origin the header is missing
    //   4. too many POST requests -> 429 with Content-Type application/problem+json
    [Fact]
    public async Task GetCourses_GoiHaiLan_LanDauMissLanSauHitVaChiQueryDbMotLan()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var first = await client.GetAsync("/api/v1/courses");
        var second = await client.GetAsync("/api/v1/courses");

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal("MISS", Assert.Single(first.Headers.GetValues("X-Cache")));
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Equal("HIT", Assert.Single(second.Headers.GetValues("X-Cache")));
        Assert.Equal(1, factory.Repository.CoursesQueryCount);
    }

    [Fact]
    public async Task PostRegistration_ThanhCong_XoaCacheVaGetSauLaMiss()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var firstGet = await client.GetAsync("/api/v1/courses");
        var secondGet = await client.GetAsync("/api/v1/courses");
        Assert.Equal("MISS", Assert.Single(firstGet.Headers.GetValues("X-Cache")));
        Assert.Equal("HIT", Assert.Single(secondGet.Headers.GetValues("X-Cache")));

        var post = await client.PostAsJsonAsync("/api/v1/courses/4/registrations", new { memberId = 1 });
        Assert.Equal(HttpStatusCode.Created, post.StatusCode);

        var afterPostGet = await client.GetAsync("/api/v1/courses");
        Assert.Equal("MISS", Assert.Single(afterPostGet.Headers.GetValues("X-Cache")));
        Assert.Equal(2, factory.Repository.CoursesQueryCount);
    }

    [Fact]
    public async Task OptionsPreflight_OriginHopLeCoHeaderOriginLaKhongCo()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        using var allowedReq = new HttpRequestMessage(HttpMethod.Options, "/api/v1/courses");
        allowedReq.Headers.Add("Origin", "http://localhost:5173");
        allowedReq.Headers.Add("Access-Control-Request-Method", "GET");
        var allowedRes = await client.SendAsync(allowedReq);

        Assert.True(allowedRes.Headers.TryGetValues("Access-Control-Allow-Origin", out var allowedValues));
        Assert.Equal("http://localhost:5173", Assert.Single(allowedValues));

        using var evilReq = new HttpRequestMessage(HttpMethod.Options, "/api/v1/courses");
        evilReq.Headers.Add("Origin", "http://evil.example.com");
        evilReq.Headers.Add("Access-Control-Request-Method", "GET");
        var evilRes = await client.SendAsync(evilReq);

        Assert.False(evilRes.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task PostRegistration_VuotGioiHan_Tra429ProblemJson()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        for (var i = 0; i < 5; i++)
        {
            var res = await client.PostAsJsonAsync("/api/v1/courses/1/registrations", new { memberId = 0 });
            Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        }

        var rejected = await client.PostAsJsonAsync("/api/v1/courses/1/registrations", new { memberId = 0 });
        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        Assert.Equal("application/problem+json", rejected.Content.Headers.ContentType?.MediaType);
    }
}

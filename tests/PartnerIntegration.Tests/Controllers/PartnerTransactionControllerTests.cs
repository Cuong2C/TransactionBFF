using Microsoft.AspNetCore.Mvc;
using PartnerIntegration.Controllers;
using System.Security.Claims;

namespace PartnerIntegration.Tests.Controllers;

public sealed class PartnerTransactionControllerTests
{
    private readonly Mock<IPartnerTransactionService> _service = new();
    private readonly PartnerTransactionController _sut;

    public PartnerTransactionControllerTests()
    {
        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim("partnerId", "P-1001")],
                authenticationType: "Test"))
        };

        _sut = new PartnerTransactionController(_service.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext }
        };
    }

    [Fact]
    public async Task Create_WhenAccepted_Returns202()
    {
        var request = CreateRequest();
        _service
            .Setup(s => s.AcceptAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(AcceptTransactionStatus.Accepted);

        var result = await _sut.Create(request, CancellationToken.None);

        var accepted = Assert.IsType<AcceptedResult>(result);
        Assert.Equal(StatusCodes.Status202Accepted, accepted.StatusCode);
    }

    [Fact]
    public async Task Create_WhenPartnerNotVerified_Returns403()
    {
        var request = CreateRequest();
        _service
            .Setup(s => s.AcceptAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(AcceptTransactionStatus.PartnerNotVerified);

        var result = await _sut.Create(request, CancellationToken.None);

        var statusCode = Assert.IsType<StatusCodeResult>(result);
        Assert.Equal(StatusCodes.Status403Forbidden, statusCode.StatusCode);
    }

    [Fact]
    public async Task Create_WhenTokenPartnerIdDiffers_Returns403()
    {
        var request = CreateRequest() with { PartnerId = "P-9999" };

        var result = await _sut.Create(request, CancellationToken.None);

        var statusCode = Assert.IsType<StatusCodeResult>(result);
        Assert.Equal(StatusCodes.Status403Forbidden, statusCode.StatusCode);
        _service.Verify(
            s => s.AcceptAsync(It.IsAny<PartnerTransactionRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private static PartnerTransactionRequest CreateRequest() =>
        new("P-1001", "TXN-99823", 250.00m, "USD", DateTimeOffset.Parse("2024-05-10T14:30:00Z"));
}

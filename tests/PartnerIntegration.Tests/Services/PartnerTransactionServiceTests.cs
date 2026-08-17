using Microsoft.Extensions.Options;
using PartnerIntegration.Application.Services;
using PartnerIntegration.Infrastructure.Messaging;

namespace PartnerIntegration.Tests.Services;

public sealed class PartnerTransactionServiceTests
{
    private const string QueueName = "partner.transactions";

    private readonly Mock<IPartnerVerifier> _verifier = new();
    private readonly Mock<IMessagePublisher> _publisher = new();
    private readonly PartnerTransactionService _sut;

    public PartnerTransactionServiceTests()
    {
        _sut = new PartnerTransactionService(
            _verifier.Object,
            _publisher.Object,
            Options.Create(new RabbitMqOptions { QueueName = QueueName }));
    }

    [Fact]
    public async Task AcceptAsync_WhenPartnerVerified_PublishesMessageAndReturnsAccepted()
    {
        var request = CreateRequest();
        _verifier
            .Setup(v => v.VerifyAsync(request.PartnerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PartnerVerificationResponse(request.PartnerId, true));

        var status = await _sut.AcceptAsync(request, CancellationToken.None);

        Assert.Equal(AcceptTransactionStatus.Accepted, status);
        _publisher.Verify(
            p => p.PublishAsync(
                It.Is<PartnerTransactionMessage>(m =>
                    m.PartnerId == request.PartnerId
                    && m.TransactionReference == request.TransactionReference
                    && m.Amount == request.Amount
                    && m.Currency == request.Currency
                    && m.Timestamp == request.Timestamp),
                QueueName,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task AcceptAsync_WhenPartnerNotVerified_DoesNotPublish()
    {
        var request = CreateRequest();
        _verifier
            .Setup(v => v.VerifyAsync(request.PartnerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PartnerVerificationResponse(request.PartnerId, false));

        var status = await _sut.AcceptAsync(request, CancellationToken.None);

        Assert.Equal(AcceptTransactionStatus.PartnerNotVerified, status);
        _publisher.Verify(
            p => p.PublishAsync(It.IsAny<PartnerTransactionMessage>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task AcceptAsync_WhenPublisherFails_DoesNotSwallowException()
    {
        var request = CreateRequest();
        _verifier
            .Setup(v => v.VerifyAsync(request.PartnerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PartnerVerificationResponse(request.PartnerId, true));
        _publisher
            .Setup(p => p.PublishAsync(It.IsAny<PartnerTransactionMessage>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("broker failed"));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.AcceptAsync(request, CancellationToken.None));
    }

    [Fact]
    public async Task AcceptAsync_WhenRequestIsNull_ThrowsAndDoesNotCallDependencies()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(
            () => _sut.AcceptAsync(null!, CancellationToken.None));

        _verifier.Verify(
            v => v.VerifyAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _publisher.Verify(
            p => p.PublishAsync(It.IsAny<PartnerTransactionMessage>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private static PartnerTransactionRequest CreateRequest() =>
        new("P-1001", "TXN-99823", 250.00m, "USD", DateTimeOffset.Parse("2024-05-10T14:30:00Z"));
}

using Moq;

using NetWorthTracker.Business.Features.Accounts.Api;
using NetWorthTracker.Business.Features.Accounts.Internal;
using NetWorthTracker.Business.Features.Accounts.Persistence;
using NetWorthTracker.Business.Persistence;

namespace NetWorthTracker.Business.Tests.Features.Accounts;

public sealed class AccountPersistenceServiceTests
{
    private static readonly DateOnly June = new(2026, 6, 1);
    private readonly Mock<IAccountRepository> _accountRepository = new();
    private readonly Mock<IAccountClosureQueryService> _eligibility = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly AccountPersistenceService _accountService;

    public AccountPersistenceServiceTests()
    {
        var factory = new Mock<IUnitOfWorkFactory>();
        factory.Setup(service => service.BeginAsync())
            .ReturnsAsync(_unitOfWork.Object);
        _accountService = new AccountPersistenceService(_accountRepository.Object, _eligibility.Object, factory.Object);
    }

    [Fact]
    public async Task An_ineligible_account_is_never_updated()
    {
        _eligibility.Setup(service => service.GetAccountClosureEligibilityAsync(1))
            .ReturnsAsync(new AccountClosureEligibility(June.AddMonths(-1), June, June));

        var result = await _accountService.CloseAccountAsync(1, June);

        Assert.Equal(AccountErrors.ClosureUnavailable, result.Error);
        _accountRepository.Verify(repository => repository.TryCloseAsync(_unitOfWork.Object, 1, June), Times.Never);
        _unitOfWork.Verify(transaction => transaction.CommitAsync(), Times.Never);
        _unitOfWork.Verify(transaction => transaction.DisposeAsync(), Times.Once);
    }

    [Fact]
    public async Task Closure_is_committed_for_the_first_day_of_the_selected_month()
    {
        _eligibility.Setup(service => service.GetAccountClosureEligibilityAsync(1))
            .ReturnsAsync(new AccountClosureEligibility(June.AddMonths(-1), null, June));
        _accountRepository.Setup(repository => repository.TryCloseAsync(_unitOfWork.Object, 1, June))
            .ReturnsAsync(true);

        var result = await _accountService.CloseAccountAsync(1, June.AddDays(10));

        Assert.True(result.IsSuccess);
        _unitOfWork.Verify(transaction => transaction.CommitAsync(), Times.Once);
    }

    [Fact]
    public async Task Closure_is_rejected_without_committing_when_the_update_affects_no_account()
    {
        _eligibility.Setup(service => service.GetAccountClosureEligibilityAsync(1))
            .ReturnsAsync(new AccountClosureEligibility(June.AddMonths(-1), null, June));
        _accountRepository.Setup(repository => repository.TryCloseAsync(_unitOfWork.Object, 1, June))
            .ReturnsAsync(false);

        var result = await _accountService.CloseAccountAsync(1, June);

        Assert.Equal(AccountErrors.ClosureUnavailable, result.Error);
        _unitOfWork.Verify(transaction => transaction.CommitAsync(), Times.Never);
        _unitOfWork.Verify(transaction => transaction.DisposeAsync(), Times.Once);
    }

    [Theory]
    [InlineData(2025, 12)]
    [InlineData(2026, 1)]
    public async Task Account_is_rejected_when_it_closes_in_or_before_its_opening_month(int year, int month)
    {
        var account = new AccountCreateDTO(
            "Checking",
            AccountType.ASSET,
            new DateOnly(2026, 1, 5),
            new DateOnly(year, month, 25));

        var result = await _accountService.AddAccountAsync(account);

        Assert.Multiple(
            () => Assert.Equal(AccountErrors.InvalidDates.Code, result.Error.Code),
            () => Assert.Equal(AccountErrors.InvalidDates.Message, result.Error.Message),
            () => _accountRepository.Verify(
                repository => repository.AddAsync(It.IsAny<AccountCreateDTO>()),
                Times.Never));
    }

    [Fact]
    public async Task Account_is_saved_when_it_closes_the_month_after_opening()
    {
        var account = new AccountCreateDTO(
            "Checking",
            AccountType.ASSET,
            new DateOnly(2025, 12, 31),
            new DateOnly(2026, 1, 1));

        var result = await _accountService.AddAccountAsync(account);

        Assert.Multiple(
            () => Assert.True(result.IsSuccess),
            () => _accountRepository.Verify(repository => repository.AddAsync(account), Times.Once));
    }

    [Fact]
    public async Task Account_is_rejected_without_saving_when_its_name_is_blank()
    {
        var account = new AccountCreateDTO(" ", AccountType.ASSET, new DateOnly(2025, 1, 1), null);

        var result = await _accountService.AddAccountAsync(account);

        Assert.Multiple(
            () => Assert.Equal(AccountErrors.InvalidName.Code, result.Error.Code),
            () => Assert.Equal(AccountErrors.InvalidName.Message, result.Error.Message),
            () => _accountRepository.Verify(
                repository => repository.AddAsync(It.IsAny<AccountCreateDTO>()),
                Times.Never));
    }

    [Fact]
    public async Task Duplicate_name_error_is_returned_when_an_account_name_is_already_taken()
    {
        var account = new AccountCreateDTO("Checking", AccountType.ASSET, new DateOnly(2025, 1, 1), null);
        _accountRepository.Setup(repository => repository.AddAsync(account))
            .ThrowsAsync(new DuplicateAccountException(new Exception()));

        var result = await _accountService.AddAccountAsync(account);

        Assert.Multiple(
            () => Assert.Equal(AccountErrors.DuplicateName.Code, result.Error.Code),
            () => Assert.Equal(AccountErrors.DuplicateName.Message, result.Error.Message));
    }
}

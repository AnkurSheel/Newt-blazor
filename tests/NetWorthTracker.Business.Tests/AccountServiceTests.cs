using Moq;

using NetWorthTracker.Business.Features.Accounts.Api;
using NetWorthTracker.Business.Features.Accounts.Internal;
using NetWorthTracker.Business.Features.Accounts.Persistence;

namespace NetWorthTracker.Business.Tests;

public sealed class AccountServiceTests
{
    private readonly Mock<IAccountRepository> _accountRepository = new();
    private readonly AccountService _accountService;

    public AccountServiceTests()
    {
        _accountService = new AccountService(_accountRepository.Object);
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
            () => _accountRepository.Verify(repository => repository.AddAsync(It.IsAny<AccountCreateDTO>()), Times.Never));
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

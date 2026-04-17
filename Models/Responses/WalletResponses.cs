using System;
using System.Collections.Generic;

namespace WalletService.Models.Responses
{
    // Base response
    public class BaseResponse
    {
        public bool isSuccess { get; set; }
        public string Message { get; set; } = string.Empty;
    }

    // Request Wallet Code Response
    public class RequestWalletCodeResponse : BaseResponse
    {
        public string VerificationCode { get; set; } = string.Empty;
    }

    // Create Wallet Response
    public class CreateWalletResponse : BaseResponse
    {
        public int WalletId { get; set; }
        public decimal Balance { get; set; }
        public DateTime DateCreated { get; set; }
    }

    // Deposit Response
    public class WalletDepositResponse : BaseResponse
    {
        public decimal NewBalance { get; set; }
        public decimal AmountDeposited { get; set; }
        public DateTime TransactionDate { get; set; }
    }

    // Withdraw Response
    public class WalletWithdrawResponse : BaseResponse
    {
        public decimal NewBalance { get; set; }
        public decimal AmountWithdrawn { get; set; }
        public DateTime TransactionDate { get; set; }
    }

    // Get Balance Response
    public class GetWalletBalanceResponse : BaseResponse
    {
        public int UserId { get; set; }
        public string UserType { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public decimal Balance { get; set; }
        public DateTime LastUpdated { get; set; }
    }

    // Transaction Item
    public class WalletTransactionItem
    {
        public int TransactionId { get; set; }
        public string TransactionType { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public decimal BalanceBefore { get; set; }
        public decimal BalanceAfter { get; set; }
        public string Remarks { get; set; } = string.Empty;
        public DateTime TransactionDate { get; set; }
    }

    // Get Transactions Response
    public class GetWalletTransactionsResponse : BaseResponse
    {
        public decimal CurrentBalance { get; set; }
        public List<WalletTransactionItem> Transactions { get; set; } = new List<WalletTransactionItem>();
        public int TotalCount { get; set; }
        public int CurrentPage { get; set; }
        public int PageSize { get; set; }
        public int TotalPages { get; set; }
    }
}

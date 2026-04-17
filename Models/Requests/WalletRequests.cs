using System;
using System.Collections.Generic;

namespace WalletService.Models.Requests
{
    // Base request with authentication
    public class BaseWalletRequest
    {
        public int UserId { get; set; }
        public string UserType { get; set; } = string.Empty; // SELLER or BUYER
        public string SessionKey { get; set; } = string.Empty;
    }

    // Request Wallet Code (for creating new wallet)
    public class RequestWalletCodeRequest : BaseWalletRequest
    {
        public string Email { get; set; } = string.Empty;
    }

    // Create Wallet Request
    public class CreateWalletRequest : BaseWalletRequest
    {
        public string Email { get; set; } = string.Empty;
        public string VerificationCode { get; set; } = string.Empty;
    }

    // Deposit to Wallet Request
    public class WalletDepositRequest : BaseWalletRequest
    {
        public decimal Amount { get; set; }
        public string ReferenceNumber { get; set; } = string.Empty;
    }

    // Withdraw from Wallet Request
    public class WalletWithdrawRequest : BaseWalletRequest
    {
        public decimal Amount { get; set; }
    }

    // Get Wallet Balance Request
    public class GetWalletBalanceRequest : BaseWalletRequest
    {
    }

    // Get Wallet Transactions Request
    public class GetWalletTransactionsRequest : BaseWalletRequest
    {
        public string TransactionType { get; set; } = string.Empty; // DEPOSIT, WITHDRAWAL, PAYMENT
        public DateTime? DateFrom { get; set; }
        public DateTime? DateTo { get; set; }
        public int? Page { get; set; }
        public int? PageSize { get; set; }
    }
}

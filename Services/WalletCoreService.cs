using System;
using System.Data;
using System.Collections.Generic;
using WalletService.Models.Requests;
using WalletService.Models.Responses;

namespace WalletService.Services
{
    public class WalletCoreService
    {
        private readonly WalletDbContext _db;

        public WalletCoreService(WalletDbContext db)
        {
            _db = db;
        }

        // Helper: Get Wallet Balance
        private decimal GetWalletBalance(int userId, string userType)
        {
            string activeStatus = _db.GetSettingsValue("ACTIVE");
            string query = "SELECT BALANCE FROM WALLETS WHERE USER_ID = " + userId +
                           " AND USER_TYPE = '" + userType + "' AND STATUS = '" + activeStatus + "'";

            var result = _db.GetData(query);
            if (result.isSuccess && result.data != null && result.data.Rows.Count > 0)
            {
                return Convert.ToDecimal(result.data.Rows[0]["BALANCE"]);
            }
            return 0;
        }

        // Helper: Update Wallet Balance
        private bool UpdateWalletBalance(int walletId, decimal newBalance)
        {
            DateTime currentDate = DateTime.Now;
            string dateUpdated = currentDate.ToString("yyyy-MM-dd HH:mm:ss");

            string query = "UPDATE WALLETS SET BALANCE = " + newBalance +
                           ", DATE_UPDATED = '" + dateUpdated +
                           "' WHERE WALLET_ID = " + walletId;

            var result = _db.ExecuteNonQuery(query);
            return result.isSuccess;
        }

        // Helper: Add Transaction Record
        private bool AddTransaction(int userId, string userType, string transactionType,
            decimal amount, decimal balanceBefore, decimal balanceAfter, string? remarks)
        {
            DateTime currentDate = DateTime.Now;
            string transactionDate = currentDate.ToString("yyyy-MM-dd HH:mm:ss");

            string query = "INSERT INTO WALLET_TRANSACTIONS (USER_ID, USER_TYPE, TRANSACTION_TYPE, " +
                           "AMOUNT, BALANCE_BEFORE, BALANCE_AFTER, REMARKS, TRANSACTION_DATE) VALUES (" +
                           userId + ", '" + userType + "', '" + transactionType + "', " +
                           amount + ", " + balanceBefore + ", " + balanceAfter + ", '" +
                           (remarks ?? "").Replace("'", "''") + "', '" + transactionDate + "')";

            var result = _db.ExecuteNonQuery(query, true);
            return result.isSuccess;
        }

        // Helper: Send Email
        private void SendWalletVerificationEmail(string toEmail, string firstName, string verificationCode)
        {
            try
            {
                using (var mail = new System.Net.Mail.MailMessage())
                {
                    mail.From = new System.Net.Mail.MailAddress("neilsalcedo29@gmail.com", "E-Wallet Registration");
                    mail.To.Add(toEmail);
                    mail.Subject = "Wallet Verification Code";

                    mail.Body = $"Hello {firstName},<br><br>" +
                               $"You have requested to create an e-wallet for your account.<br><br>" +
                               $"<strong>Your verification code is: {verificationCode}</strong><br><br>" +
                               $"This code will expire in 10 minutes.<br>" +
                               $"Please enter this code to create your wallet.<br><br>" +
                               $"If you did not request this, please ignore this email.<br><br>" +
                               $"Thank you!";

                    mail.IsBodyHtml = true;

                    using (var smtp = new System.Net.Mail.SmtpClient("smtp.gmail.com", 587))
                    {
                        smtp.Credentials = new System.Net.NetworkCredential("neilsalcedo29@gmail.com", "fnjf zcnd wnkg naua");
                        smtp.EnableSsl = true;
                        smtp.Send(mail);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Email sending failed: {ex.Message}");
            }
        }

        // Helper: Check Session Active
        public bool CheckSessionActive(string sessionKey, string userType)
        {
            string activeStatus = _db.GetSettingsValue("ACTIVE");
            string checkQuery = "";

            if (userType.ToUpper() == "SELLER")
            {
                checkQuery = "SELECT COUNT(*) FROM SELLER_SESSION WHERE SESSION_KEY = '" + sessionKey.Replace("'", "''") + 
                            "' AND SESSION_STATUS = '" + activeStatus + "'";
            }
            else if (userType.ToUpper() == "BUYER")
            {
                checkQuery = "SELECT COUNT(*) FROM BUYER_SESSION WHERE SESSION_KEY = '" + sessionKey.Replace("'", "''") + 
                            "' AND SESSION_STATUS = '" + activeStatus + "'";
            }
            else
            {
                return false;
            }

            var result = _db.GetData(checkQuery);
            if (result.isSuccess && result.data != null && result.data.Rows.Count > 0)
            {
                int count = Convert.ToInt32(result.data.Rows[0][0]);
                return count > 0;
            }
            return false;
        }

        // Helper: Get User ID from Session
        public int GetUserIdFromSession(string sessionKey, string userType)
        {
            string query = "";

            if (userType.ToUpper() == "SELLER")
            {
                query = "SELECT SELLER_ID FROM SELLER_SESSION WHERE SESSION_KEY = '" + sessionKey.Replace("'", "''") + "'";
            }
            else if (userType.ToUpper() == "BUYER")
            {
                query = "SELECT BUYER_ID FROM BUYER_SESSION WHERE SESSION_KEY = '" + sessionKey.Replace("'", "''") + "'";
            }
            else
            {
                return -1;
            }

            var result = _db.GetData(query);
            if (result.isSuccess && result.data != null && result.data.Rows.Count > 0)
            {
                return Convert.ToInt32(result.data.Rows[0][0]);
            }
            return -1;
        }

        // Helper: Verify User Email
        private (bool success, string firstName) VerifyUserEmail(int userId, string userType, string email)
        {
            string activeStatus = _db.GetSettingsValue("ACTIVE");
            string query = "";

            if (userType.ToUpper() == "SELLER")
            {
                query = "SELECT SELLER_ID, SELLER_EMAIL, SELLER_FIRST_NAME FROM SELLERS WHERE SELLER_ID = " + userId +
                        " AND SELLER_EMAIL = '" + email.Replace("'", "''") + "' AND SELLER_STATUS = '" + activeStatus + "'";
            }
            else if (userType.ToUpper() == "BUYER")
            {
                query = "SELECT BUYER_ID, BUYER_EMAIL, BUYER_FIRST_NAME FROM BUYERS WHERE BUYER_ID = " + userId +
                        " AND BUYER_EMAIL = '" + email.Replace("'", "''") + "' AND BUYER_STATUS = '" + activeStatus + "'";
            }
            else
            {
                return (false, "");
            }

            var result = _db.GetData(query);
            if (result.isSuccess && result.data != null && result.data.Rows.Count > 0)
            {
                string firstName = result.data.Rows[0][2]?.ToString() ?? "";
                return (true, firstName);
            }
            return (false, "");
        }

        // API: Request Wallet Code
        public RequestWalletCodeResponse RequestWalletCode(RequestWalletCodeRequest r)
        {
            var resp = new RequestWalletCodeResponse();
            string activeStatus = _db.GetSettingsValue("ACTIVE");
            string inactiveStatus = _db.GetSettingsValue("INACTIVE");

            var userVerify = VerifyUserEmail(r.UserId, r.UserType, r.Email);
            if (!userVerify.success)
            {
                resp.isSuccess = false;
                resp.Message = "User not found or email does not match";
                return resp;
            }

            string checkWalletQuery = "SELECT WALLET_ID FROM WALLETS WHERE USER_ID = " + r.UserId +
                                     " AND USER_TYPE = '" + r.UserType + "'";
            var walletExists = _db.GetData(checkWalletQuery);
            if (walletExists.isSuccess && walletExists.data != null && walletExists.data.Rows.Count > 0)
            {
                resp.isSuccess = false;
                resp.Message = "Wallet already exists for this user";
                return resp;
            }

            string deactivateQuery = "UPDATE WALLET_CODES SET STATUS = '" + inactiveStatus +
                                    "' WHERE USER_ID = " + r.UserId + " AND USER_TYPE = '" + r.UserType +
                                    "' AND STATUS = '" + activeStatus + "'";
            _db.ExecuteNonQuery(deactivateQuery);

            string verificationCode = new Random().Next(100000, 999999).ToString();
            DateTime currentDate = DateTime.Now;
            string dateCreated = currentDate.ToString("yyyy-MM-dd HH:mm:ss");
            string expiryDate = currentDate.AddMinutes(10).ToString("yyyy-MM-dd HH:mm:ss");

            string insertQuery = "INSERT INTO WALLET_CODES (USER_ID, USER_TYPE, EMAIL, VERIFICATION_CODE, " +
                                "EXPIRY_DATE, STATUS, DATE_CREATED) VALUES (" +
                                r.UserId + ", '" + r.UserType + "', '" + r.Email.Replace("'", "''") + "', '" +
                                verificationCode + "', '" + expiryDate + "', '" + activeStatus + "', '" + dateCreated + "')";

            var insertResult = _db.ExecuteNonQuery(insertQuery, true);

            if (insertResult.isSuccess)
            {
                SendWalletVerificationEmail(r.Email, userVerify.firstName, verificationCode);
                resp.isSuccess = true;
                resp.Message = "Verification code sent to your email";
                resp.VerificationCode = verificationCode;
            }
            else
            {
                resp.isSuccess = false;
                resp.Message = "Failed to generate verification code";
            }

            return resp;
        }

        // API: Create Wallet
        public CreateWalletResponse CreateWallet(CreateWalletRequest r)
        {
            var resp = new CreateWalletResponse();
            string activeStatus = _db.GetSettingsValue("ACTIVE");
            DateTime currentDate = DateTime.Now;
            string dateCreated = currentDate.ToString("yyyy-MM-dd HH:mm:ss");

            string checkWalletQuery = "SELECT WALLET_ID FROM WALLETS WHERE USER_ID = " + r.UserId +
                                     " AND USER_TYPE = '" + r.UserType + "'";
            var existingWallet = _db.GetData(checkWalletQuery);
            if (existingWallet.isSuccess && existingWallet.data != null && existingWallet.data.Rows.Count > 0)
            {
                resp.isSuccess = false;
                resp.Message = "Wallet already exists for this user";
                return resp;
            }

            string verifyQuery = "SELECT WALLET_CODE_ID FROM WALLET_CODES WHERE USER_ID = " + r.UserId +
                                " AND USER_TYPE = '" + r.UserType + "' AND EMAIL = '" + r.Email.Replace("'", "''") +
                                "' AND VERIFICATION_CODE = '" + r.VerificationCode + "' AND STATUS = '" + activeStatus +
                                "' AND EXPIRY_DATE > NOW()";

            var verifyData = _db.GetData(verifyQuery);

            if (!verifyData.isSuccess || verifyData.data == null || verifyData.data.Rows.Count == 0)
            {
                resp.isSuccess = false;
                resp.Message = "Invalid or expired verification code";
                return resp;
            }

            int walletCodeId = Convert.ToInt32(verifyData.data.Rows[0]["WALLET_CODE_ID"]);

            string insertWalletQuery = "INSERT INTO WALLETS (USER_ID, USER_TYPE, BALANCE, STATUS, DATE_CREATED) " +
                                      "VALUES (" + r.UserId + ", '" + r.UserType + "', 0, '" + activeStatus + "', '" + dateCreated + "')";

            var insertResult = _db.ExecuteNonQuery(insertWalletQuery, true);

            if (insertResult.isSuccess)
            {
                string usedStatus = _db.GetSettingsValue("USED");
                string updateCodeQuery = "UPDATE WALLET_CODES SET STATUS = '" + usedStatus +
                                        "', DATE_USED = '" + dateCreated + "' WHERE WALLET_CODE_ID = " + walletCodeId;
                _db.ExecuteNonQuery(updateCodeQuery);

                resp.isSuccess = true;
                resp.Message = "Wallet created successfully!";
                resp.WalletId = insertResult.id;
                resp.Balance = 0;
                resp.DateCreated = currentDate;
            }
            else
            {
                resp.isSuccess = false;
                resp.Message = insertResult.message;
            }

            return resp;
        }

        // API: Deposit to Wallet
        public WalletDepositResponse DepositToWallet(WalletDepositRequest r)
        {
            var resp = new WalletDepositResponse();

            if (r.Amount <= 0)
            {
                resp.isSuccess = false;
                resp.Message = "Deposit amount must be greater than 0";
                return resp;
            }

            string activeStatus = _db.GetSettingsValue("ACTIVE");
            string checkWalletQuery = "SELECT WALLET_ID, BALANCE FROM WALLETS WHERE USER_ID = " + r.UserId +
                                     " AND USER_TYPE = '" + r.UserType + "' AND STATUS = '" + activeStatus + "'";

            var walletData = _db.GetData(checkWalletQuery);

            if (!walletData.isSuccess || walletData.data == null || walletData.data.Rows.Count == 0)
            {
                resp.isSuccess = false;
                resp.Message = "No wallet found. Please create a wallet first.";
                return resp;
            }

            int walletId = Convert.ToInt32(walletData.data.Rows[0]["WALLET_ID"]);
            decimal balanceBefore = Convert.ToDecimal(walletData.data.Rows[0]["BALANCE"]);
            decimal balanceAfter = balanceBefore + r.Amount;

            if (UpdateWalletBalance(walletId, balanceAfter))
            {
                if (AddTransaction(r.UserId, r.UserType, "DEPOSIT", r.Amount, balanceBefore, balanceAfter, r.ReferenceNumber))
                {
                    resp.isSuccess = true;
                    resp.Message = "Deposit successful!";
                    resp.NewBalance = balanceAfter;
                    resp.AmountDeposited = r.Amount;
                    resp.TransactionDate = DateTime.Now;
                }
                else
                {
                    UpdateWalletBalance(walletId, balanceBefore);
                    resp.isSuccess = false;
                    resp.Message = "Failed to record transaction";
                }
            }
            else
            {
                resp.isSuccess = false;
                resp.Message = "Failed to update balance";
            }

            return resp;
        }

        // API: Withdraw from Wallet
        public WalletWithdrawResponse WithdrawFromWallet(WalletWithdrawRequest r)
        {
            var resp = new WalletWithdrawResponse();

            if (r.Amount <= 0)
            {
                resp.isSuccess = false;
                resp.Message = "Withdrawal amount must be greater than 0";
                return resp;
            }

            string activeStatus = _db.GetSettingsValue("ACTIVE");
            string checkWalletQuery = "SELECT WALLET_ID, BALANCE FROM WALLETS WHERE USER_ID = " + r.UserId +
                                     " AND USER_TYPE = '" + r.UserType + "' AND STATUS = '" + activeStatus + "'";

            var walletData = _db.GetData(checkWalletQuery);

            if (!walletData.isSuccess || walletData.data == null || walletData.data.Rows.Count == 0)
            {
                resp.isSuccess = false;
                resp.Message = "No wallet found. Please create a wallet first.";
                return resp;
            }

            int walletId = Convert.ToInt32(walletData.data.Rows[0]["WALLET_ID"]);
            decimal balanceBefore = Convert.ToDecimal(walletData.data.Rows[0]["BALANCE"]);

            if (balanceBefore < r.Amount)
            {
                resp.isSuccess = false;
                resp.Message = "Insufficient balance";
                return resp;
            }

            decimal balanceAfter = balanceBefore - r.Amount;

            if (UpdateWalletBalance(walletId, balanceAfter))
            {
                string remarks = "Withdrawal request";
                if (AddTransaction(r.UserId, r.UserType, "WITHDRAWAL", r.Amount, balanceBefore, balanceAfter, remarks))
                {
                    resp.isSuccess = true;
                    resp.Message = "Withdrawal successful!";
                    resp.NewBalance = balanceAfter;
                    resp.AmountWithdrawn = r.Amount;
                    resp.TransactionDate = DateTime.Now;
                }
                else
                {
                    UpdateWalletBalance(walletId, balanceBefore);
                    resp.isSuccess = false;
                    resp.Message = "Failed to record transaction";
                }
            }
            else
            {
                resp.isSuccess = false;
                resp.Message = "Failed to update balance";
            }

            return resp;
        }

        // API: Get Wallet Balance
        public GetWalletBalanceResponse GetWalletBalance(GetWalletBalanceRequest r)
        {
            var resp = new GetWalletBalanceResponse();

            string activeStatus = _db.GetSettingsValue("ACTIVE");
            string checkWalletQuery = "SELECT BALANCE FROM WALLETS WHERE USER_ID = " + r.UserId +
                                     " AND USER_TYPE = '" + r.UserType + "' AND STATUS = '" + activeStatus + "'";

            var walletData = _db.GetData(checkWalletQuery);

            decimal balance = 0;
            bool walletExists = walletData.isSuccess && walletData.data != null && walletData.data.Rows.Count > 0;

            if (walletExists)
            {
                balance = Convert.ToDecimal(walletData.data.Rows[0]["BALANCE"]);
            }

            string userName = "";
            if (r.UserType.ToUpper() == "SELLER")
            {
                string nameQuery = "SELECT SELLER_USERNAME FROM SELLERS WHERE SELLER_ID = " + r.UserId;
                var nameData = _db.GetData(nameQuery);
                if (nameData.isSuccess && nameData.data != null && nameData.data.Rows.Count > 0)
                    userName = nameData.data.Rows[0][0]?.ToString() ?? "";
            }
            else if (r.UserType.ToUpper() == "BUYER")
            {
                string nameQuery = "SELECT BUYER_USERNAME FROM BUYERS WHERE BUYER_ID = " + r.UserId;
                var nameData = _db.GetData(nameQuery);
                if (nameData.isSuccess && nameData.data != null && nameData.data.Rows.Count > 0)
                    userName = nameData.data.Rows[0][0]?.ToString() ?? "";
            }

            resp.isSuccess = true;
            resp.Message = walletExists ? "Balance retrieved successfully" : "No wallet found. Please create a wallet first.";
            resp.UserId = r.UserId;
            resp.UserType = r.UserType;
            resp.UserName = userName;
            resp.Balance = balance;
            resp.LastUpdated = DateTime.Now;

            return resp;
        }

        // API: Get Wallet Transactions
        public GetWalletTransactionsResponse GetWalletTransactions(GetWalletTransactionsRequest r)
        {
            var resp = new GetWalletTransactionsResponse();
            resp.Transactions = new List<WalletTransactionItem>();

            string activeStatus = _db.GetSettingsValue("ACTIVE");
            string checkWalletQuery = "SELECT BALANCE FROM WALLETS WHERE USER_ID = " + r.UserId +
                                     " AND USER_TYPE = '" + r.UserType + "' AND STATUS = '" + activeStatus + "'";

            var walletData = _db.GetData(checkWalletQuery);

            if (!walletData.isSuccess || walletData.data == null || walletData.data.Rows.Count == 0)
            {
                resp.isSuccess = false;
                resp.Message = "No wallet found. Please create a wallet first.";
                resp.CurrentBalance = 0;
                return resp;
            }

            resp.CurrentBalance = Convert.ToDecimal(walletData.data.Rows[0]["BALANCE"]);

            string query = "SELECT TRANSACTION_ID, TRANSACTION_TYPE, AMOUNT, BALANCE_BEFORE, " +
                           "BALANCE_AFTER, REMARKS, TRANSACTION_DATE " +
                           "FROM WALLET_TRANSACTIONS WHERE USER_ID = " + r.UserId +
                           " AND USER_TYPE = '" + r.UserType + "'";

            if (!string.IsNullOrEmpty(r.TransactionType))
            {
                query += " AND TRANSACTION_TYPE = '" + r.TransactionType + "'";
            }

            if (r.DateFrom.HasValue)
            {
                string dateFrom = r.DateFrom.Value.ToString("yyyy-MM-dd HH:mm:ss");
                query += " AND TRANSACTION_DATE >= '" + dateFrom + "'";
            }

            if (r.DateTo.HasValue)
            {
                string dateTo = r.DateTo.Value.ToString("yyyy-MM-dd HH:mm:ss");
                query += " AND TRANSACTION_DATE <= '" + dateTo + "'";
            }

            query += " ORDER BY TRANSACTION_DATE DESC";

            var getData = _db.GetData(query);

            if (getData.isSuccess && getData.data != null && getData.data.Rows.Count > 0)
            {
                foreach (DataRow dr in getData.data.Rows)
                {
                    var item = new WalletTransactionItem();
                    item.TransactionId = Convert.ToInt32(dr["TRANSACTION_ID"]);
                    item.TransactionType = dr["TRANSACTION_TYPE"]?.ToString() ?? "";
                    item.Amount = Convert.ToDecimal(dr["AMOUNT"]);
                    item.BalanceBefore = Convert.ToDecimal(dr["BALANCE_BEFORE"]);
                    item.BalanceAfter = Convert.ToDecimal(dr["BALANCE_AFTER"]);
                    item.Remarks = dr["REMARKS"]?.ToString() ?? "";
                    item.TransactionDate = Convert.ToDateTime(dr["TRANSACTION_DATE"]);

                    resp.Transactions.Add(item);
                }

                resp.TotalCount = resp.Transactions.Count;
                resp.isSuccess = true;
                resp.Message = "Transactions retrieved successfully";
            }
            else
            {
                resp.isSuccess = true;
                resp.Message = "No transactions found";
                resp.TotalCount = 0;
            }

            return resp;
        }
    }
}

using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System;
using WalletService.Models.Requests;
using WalletService.Models.Responses;
using WalletService.Services;

namespace WalletService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class WalletController : ControllerBase
    {
        private readonly WalletCoreService _walletService;
        private readonly WalletDbContext _db;
        private readonly ILogger<WalletController> _logger;

        public WalletController(WalletCoreService walletService, WalletDbContext db, ILogger<WalletController> logger)
        {
            _walletService = walletService;
            _db = db;
            _logger = logger;
        }

        // Helper to validate session
        private bool ValidateSession(string sessionKey, string userType, int userId, out string errorMessage)
        {
            errorMessage = "";

            if (string.IsNullOrEmpty(sessionKey))
            {
                errorMessage = "Session key is required";
                return false;
            }

            if (!_walletService.CheckSessionActive(sessionKey, userType))
            {
                errorMessage = "Invalid or expired session. Please login again.";
                return false;
            }

            int sessionUserId = _walletService.GetUserIdFromSession(sessionKey, userType);
            if (sessionUserId != userId)
            {
                errorMessage = "User ID does not match session";
                return false;
            }

            return true;
        }

        [HttpPost("RequestWalletCode")]
        public IActionResult RequestWalletCode([FromBody] RequestWalletCodeRequest r)
        {
            var resp = new RequestWalletCodeResponse();

            if (r.UserId <= 0)
            {
                resp.Message = "Please provide User ID";
                return BadRequest(resp);
            }

            if (string.IsNullOrEmpty(r.SessionKey))
            {
                resp.Message = "Please provide Session Key";
                return BadRequest(resp);
            }

            if (string.IsNullOrEmpty(r.UserType) || (r.UserType.ToUpper() != "SELLER" && r.UserType.ToUpper() != "BUYER"))
            {
                resp.Message = "Valid User Type (SELLER or BUYER) is required";
                return BadRequest(resp);
            }

            if (string.IsNullOrEmpty(r.Email))
            {
                resp.Message = "Please provide Email";
                return BadRequest(resp);
            }

            if (!ValidateSession(r.SessionKey, r.UserType, r.UserId, out string errorMsg))
            {
                resp.isSuccess = false;
                resp.Message = errorMsg;
                return Unauthorized(resp);
            }

            resp = _walletService.RequestWalletCode(r);

            if (resp.isSuccess)
                return Ok(resp);
            else
                return BadRequest(resp);
        }

        [HttpPost("CreateWallet")]
        public IActionResult CreateWallet([FromBody] CreateWalletRequest r)
        {
            var resp = new CreateWalletResponse();

            if (r.UserId <= 0)
            {
                resp.Message = "Please provide User ID";
                return BadRequest(resp);
            }

            if (string.IsNullOrEmpty(r.SessionKey))
            {
                resp.Message = "Please provide Session Key";
                return BadRequest(resp);
            }

            if (string.IsNullOrEmpty(r.UserType) || (r.UserType.ToUpper() != "SELLER" && r.UserType.ToUpper() != "BUYER"))
            {
                resp.Message = "Valid User Type (SELLER or BUYER) is required";
                return BadRequest(resp);
            }

            if (string.IsNullOrEmpty(r.Email))
            {
                resp.Message = "Please provide Email";
                return BadRequest(resp);
            }

            if (string.IsNullOrEmpty(r.VerificationCode))
            {
                resp.Message = "Please provide Verification Code";
                return BadRequest(resp);
            }

            if (!ValidateSession(r.SessionKey, r.UserType, r.UserId, out string errorMsg))
            {
                resp.isSuccess = false;
                resp.Message = errorMsg;
                return Unauthorized(resp);
            }

            resp = _walletService.CreateWallet(r);

            if (resp.isSuccess)
                return Ok(resp);
            else
                return BadRequest(resp);
        }

        [HttpPost("DepositToWallet")]
        public IActionResult DepositToWallet([FromBody] WalletDepositRequest r)
        {
            var resp = new WalletDepositResponse();

            if (r.UserId <= 0)
            {
                resp.Message = "Please provide User ID";
                return BadRequest(resp);
            }

            if (string.IsNullOrEmpty(r.SessionKey))
            {
                resp.Message = "Please provide Session Key";
                return BadRequest(resp);
            }

            if (string.IsNullOrEmpty(r.UserType) || (r.UserType.ToUpper() != "SELLER" && r.UserType.ToUpper() != "BUYER"))
            {
                resp.Message = "Valid User Type (SELLER or BUYER) is required";
                return BadRequest(resp);
            }

            if (r.Amount <= 0)
            {
                resp.Message = "Deposit amount must be greater than 0";
                return BadRequest(resp);
            }

            if (!ValidateSession(r.SessionKey, r.UserType, r.UserId, out string errorMsg))
            {
                resp.isSuccess = false;
                resp.Message = errorMsg;
                return Unauthorized(resp);
            }

            resp = _walletService.DepositToWallet(r);

            if (resp.isSuccess)
                return Ok(resp);
            else
                return BadRequest(resp);
        }

        [HttpPost("WithdrawFromWallet")]
        public IActionResult WithdrawFromWallet([FromBody] WalletWithdrawRequest r)
        {
            var resp = new WalletWithdrawResponse();

            if (r.UserId <= 0)
            {
                resp.Message = "Please provide User ID";
                return BadRequest(resp);
            }

            if (string.IsNullOrEmpty(r.SessionKey))
            {
                resp.Message = "Please provide Session Key";
                return BadRequest(resp);
            }

            if (string.IsNullOrEmpty(r.UserType) || (r.UserType.ToUpper() != "SELLER" && r.UserType.ToUpper() != "BUYER"))
            {
                resp.Message = "Valid User Type (SELLER or BUYER) is required";
                return BadRequest(resp);
            }

            if (r.Amount <= 0)
            {
                resp.Message = "Withdrawal amount must be greater than 0";
                return BadRequest(resp);
            }

            if (!ValidateSession(r.SessionKey, r.UserType, r.UserId, out string errorMsg))
            {
                resp.isSuccess = false;
                resp.Message = errorMsg;
                return Unauthorized(resp);
            }

            resp = _walletService.WithdrawFromWallet(r);

            if (resp.isSuccess)
                return Ok(resp);
            else
                return BadRequest(resp);
        }

        [HttpPost("GetWalletBalance")]
        public IActionResult GetWalletBalance([FromBody] GetWalletBalanceRequest r)
        {
            var resp = new GetWalletBalanceResponse();

            if (r.UserId <= 0)
            {
                resp.Message = "Please provide User ID";
                return BadRequest(resp);
            }

            if (string.IsNullOrEmpty(r.SessionKey))
            {
                resp.Message = "Please provide Session Key";
                return BadRequest(resp);
            }

            if (string.IsNullOrEmpty(r.UserType) || (r.UserType.ToUpper() != "SELLER" && r.UserType.ToUpper() != "BUYER"))
            {
                resp.Message = "Valid User Type (SELLER or BUYER) is required";
                return BadRequest(resp);
            }

            if (!ValidateSession(r.SessionKey, r.UserType, r.UserId, out string errorMsg))
            {
                resp.isSuccess = false;
                resp.Message = errorMsg;
                return Unauthorized(resp);
            }

            resp = _walletService.GetWalletBalance(r);

            if (resp.isSuccess)
                return Ok(resp);
            else
                return BadRequest(resp);
        }

        [HttpPost("GetWalletTransactions")]
        public IActionResult GetWalletTransactions([FromBody] GetWalletTransactionsRequest r)
        {
            var resp = new GetWalletTransactionsResponse();

            if (r.UserId <= 0)
            {
                resp.Message = "Please provide User ID";
                return BadRequest(resp);
            }

            if (string.IsNullOrEmpty(r.SessionKey))
            {
                resp.Message = "Please provide Session Key";
                return BadRequest(resp);
            }

            if (string.IsNullOrEmpty(r.UserType) || (r.UserType.ToUpper() != "SELLER" && r.UserType.ToUpper() != "BUYER"))
            {
                resp.Message = "Valid User Type (SELLER or BUYER) is required";
                return BadRequest(resp);
            }

            if (!ValidateSession(r.SessionKey, r.UserType, r.UserId, out string errorMsg))
            {
                resp.isSuccess = false;
                resp.Message = errorMsg;
                return Unauthorized(resp);
            }

            resp = _walletService.GetWalletTransactions(r);

            if (resp.isSuccess)
                return Ok(resp);
            else
                return BadRequest(resp);
        }
    }
}

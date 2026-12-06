using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Orders.FrontStoreWeb.ViewModels;
using VibeCommerce.Module.Orders.Services;

namespace VibeCommerce.Module.Orders.FrontStoreWeb.Controllers;

/// <summary>The customer's affiliate page: apply, then links, visits, commissions and payouts (rules in IAffiliateProgramService).</summary>
[Area("Orders")]
[Authorize]
public class AffiliateController(
    IAffiliateProgramService program,
    IWorkContext workContext,
    IRepositoryWithTypedId<Country, string> countryRepository,
    IRepository<StateOrProvince> stateRepository) : Controller
{
    private const int PageSize = 10;

    private readonly IAffiliateProgramService _program = program;
    private readonly IWorkContext _workContext = workContext;
    private readonly IRepositoryWithTypedId<Country, string> _countryRepository = countryRepository;
    private readonly IRepository<StateOrProvince> _stateRepository = stateRepository;

    [HttpGet("user/affiliate")]
    public async Task<IActionResult> Index(int page = 1)
    {
        var user = await _workContext.GetCurrentUser();
        var model = await Build(user, page);
        if (model == null)
        {
            return NotFound();
        }

        return View(model);
    }

    [HttpPost("user/affiliate/apply")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Apply(AffiliateApplicationForm form)
    {
        var user = await _workContext.GetCurrentUser();
        var result = await _program.Apply(user.Id, form);
        if (result.Success)
        {
            return RedirectToAction(nameof(Index));
        }

        var model = await Build(user, 1, form);
        model.Error = _program.Describe(result.Error);
        model.ErrorForm = "apply";
        return View(nameof(Index), model);
    }

    [HttpPost("user/affiliate/profile")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(AffiliateProfileForm form)
    {
        var user = await _workContext.GetCurrentUser();
        var result = await _program.UpdateProfile(user.Id, form);
        if (result.Success)
        {
            TempData["AffiliateMessage"] = "saved";
            return RedirectToAction(nameof(Index));
        }

        var model = await Build(user, 1, profile: form);
        model.Error = _program.Describe(result.Error);
        model.ErrorForm = "profile";
        return View(nameof(Index), model);
    }

    [HttpPost("user/affiliate/links")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateLink(AffiliateShortLinkForm form)
    {
        var user = await _workContext.GetCurrentUser();
        var result = await _program.CreateShortLink(user.Id, form, Request.Host.Host);
        if (result.Success)
        {
            TempData["AffiliateMessage"] = "link";
            TempData["AffiliateLink"] = result.Value.Code;
            return Redirect(Url.Content("~/user/affiliate") + "#short-links");
        }

        var model = await Build(user, 1);
        model.Error = _program.Describe(result.Error);
        model.ErrorForm = "link";
        model.LinkForm = form;
        return View(nameof(Index), model);
    }

    [HttpPost("user/affiliate/links/{id:long}/delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteLink(long id)
    {
        var user = await _workContext.GetCurrentUser();
        await _program.DeleteShortLink(user.Id, id);
        return Redirect(Url.Content("~/user/affiliate") + "#short-links");
    }

    [HttpPost("user/affiliate/payout")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Payout()
    {
        var user = await _workContext.GetCurrentUser();
        var result = await _program.RequestPayout(user.Id);
        if (result.Success)
        {
            TempData["AffiliateMessage"] = "payout";
            return RedirectToAction(nameof(Index));
        }

        var model = await Build(user, 1);
        model.Error = _program.Describe(result.Error);
        model.ErrorForm = "payout";
        return View(nameof(Index), model);
    }

    /// <summary>Null when the program is closed and the customer is not an affiliate.</summary>
    private async Task<AffiliatePageVm> Build(User user, int page, AffiliateApplicationForm application = null, AffiliateProfileForm profile = null)
    {
        var account = await _program.GetAccount(user.Id);
        if (account.Affiliate == null && !account.Program.Enabled)
        {
            return null;
        }

        var model = new AffiliatePageVm { Account = account };
        var affiliate = account.Affiliate;
        if (affiliate is { Status: AffiliateStatus.Active or AffiliateStatus.Suspended })
        {
            model.Dashboard = await _program.GetDashboard(user.Id, 30);
            model.Commissions = await _program.GetCommissions(user.Id, page, PageSize);
            model.Payouts = await _program.GetPayouts(user.Id);
            var origin = $"{Request.Scheme}://{Request.Host}";
            model.HomeUrl = AffiliateLink.AppendTo(origin + Url.Content("~/"), affiliate.LinkParameter, affiliate.LinkValue);
            model.HomeQr = QrCode.PngDataUrl(model.HomeUrl);
            model.ShortLinks = [.. (await _program.GetShortLinks(user.Id)).Select(x =>
            {
                var url = $"{origin}/go/{x.Code}";
                return new AffiliateShortLinkVm(x, url, QrCode.PngDataUrl(url));
            })];
            model.Profile = profile ?? new AffiliateProfileForm
            {
                Phone = affiliate.Phone,
                FriendlyUrlName = affiliate.FriendlyUrlName,
                Channels = affiliate.Channels,
                PayoutBankName = affiliate.PayoutBankName,
                PayoutAccountNumber = affiliate.PayoutAccountNumber,
                PayoutAccountHolder = affiliate.PayoutAccountHolder
            };
        }

        if (account.CanApply)
        {
            model.Application = application ?? new AffiliateApplicationForm
            {
                FullName = affiliate?.FullName ?? user.FullName,
                Phone = affiliate?.Phone ?? user.PhoneNumber,
                CountryId = affiliate?.CountryId,
                StateOrProvinceId = affiliate?.StateOrProvinceId,
                FriendlyUrlName = affiliate?.FriendlyUrlName,
                Channels = affiliate?.Channels,
                PayoutBankName = affiliate?.PayoutBankName,
                PayoutAccountNumber = affiliate?.PayoutAccountNumber,
                PayoutAccountHolder = affiliate?.PayoutAccountHolder
            };
            model.Countries = await _countryRepository.Query().Where(x => x.IsBillingEnabled || x.IsShippingEnabled).OrderBy(x => x.Name)
                .Select(x => new SelectListItem(x.Name, x.Id)).ToListAsync();
            model.Application.CountryId ??= model.Countries.FirstOrDefault(x => x.Value == "VN")?.Value ?? model.Countries.FirstOrDefault()?.Value;
            var countryId = model.Application.CountryId;
            model.StatesOrProvinces = await _stateRepository.Query().Where(x => x.CountryId == countryId).OrderBy(x => x.Name)
                .Select(x => new SelectListItem(x.Name, x.Id.ToString())).ToListAsync();
        }

        return model;
    }
}

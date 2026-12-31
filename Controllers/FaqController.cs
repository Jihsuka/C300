using C300.Models;
using C300.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace C300.Controllers
{
    public class FaqController : Controller
    {
        #region Display FAQ list
        public async Task<IActionResult> Faq(CancellationToken ct)
        {
            var list = (await Db.QueryAsync<Faqmodel>(
                "SELECT FaqID, FaqTitle, FaqDescription, FaqAnswer FROM FAQ ORDER BY FaqID",
                cancellationToken: ct)).ToList();
            return View(list);
        }

        public IActionResult Index()
                {
                    return RedirectToAction("Faq");
                }
        #endregion

        #region FAQ description
        public async Task<IActionResult> FaqDesc(int id, CancellationToken ct)
        {
            var list = (await Db.QueryAsync<Faqmodel>(
                "SELECT FaqID, FaqTitle, FaqDescription, FaqAnswer FROM FAQ WHERE FaqID = @id",
                new { id },
                ct)).ToList();

            if (list.Count == 0)
            {
                TempData["Message"] = "FAQ not found";
                TempData["MsgType"] = "warning";
                return RedirectToAction("Faq");
            }
            return View(list);
        }
        #endregion

        #region Edit FAQ view
        [Authorize(Roles = "admin")]
        public async Task<IActionResult> Edit(int id, CancellationToken ct)
        {
            var faq = await Db.QueryFirstOrDefaultAsync<Faqmodel>(
                "SELECT FaqID, FaqTitle, FaqDescription, FaqAnswer FROM FAQ WHERE FaqID = @id",
                new { id },
                ct);

            if (faq is null)
            {
                TempData["Message"] = "FAQ not found";
                TempData["MsgType"] = "warning";
                return RedirectToAction("Faq");
            }

            return View(faq);
        }
        #endregion

        #region Edit FAQ post
        [Authorize(Roles = "admin")]
        [HttpPost]
        public async Task<IActionResult> Edit(Faqmodel faq, CancellationToken ct)
        {
            if (!ModelState.IsValid)
            {
                TempData["Message"] = "Invalid Input";
                TempData["MsgType"] = "warning";
                return View("Edit", faq);
            }

            var res = await Db.ExecuteAsync(
                "UPDATE FAQ SET FaqTitle = @title, FaqAnswer = @answer WHERE FaqID = @id",
                new { id = faq.FaqID, title = faq.FaqTitle, answer = faq.FaqAnswer },
                ct);

            if (res == 1)
            {
                TempData["Message"] = "FAQ Updated";
                TempData["MsgType"] = "success";
            }
            else
            {
                TempData["Message"] = "FAQ could not be updated.";
                TempData["MsgType"] = "danger";
            }
            return RedirectToAction("Faq");
        }
        #endregion

        #region Delete FAQ
        [Authorize(Roles = "admin")]
        public async Task<IActionResult> Delete(int id, CancellationToken ct)
        {
            var res = await Db.ExecuteAsync("DELETE FROM FAQ WHERE FaqID = @id", new { id }, ct);
            if (res == 1)
            {
                TempData["Message"] = "FAQ Deleted";
                TempData["MsgType"] = "success";
            }
            else
            {
                TempData["Message"] = "FAQ does not exist or could not be deleted";
                TempData["MsgType"] = "warning";
            }
            return RedirectToAction("Faq");
        }
        #endregion

        #region Create FAQ view
        [Authorize(Roles = "admin")]
        public IActionResult Create()
        {
            return View();
        }
        #endregion

        #region Create FAQ post
        [Authorize(Roles = "admin")]
        [HttpPost]
        public async Task<IActionResult> Create(Faqmodel faq, CancellationToken ct)
        {
            if (!ModelState.IsValid)
            {
                TempData["Message"] = "Invalid Input";
                TempData["MsgType"] = "warning";
                return View(faq);
            }

            var res = await Db.ExecuteAsync(
                "INSERT INTO FAQ(FaqTitle, FaqDescription, FaqAnswer) VALUES(@title, @description, @answer)",
                new { title = faq.FaqTitle, description = faq.FaqDescription ?? "", answer = faq.FaqAnswer },
                ct);

            if (res == 1)
            {
                TempData["Message"] = "FAQ Created";
                TempData["MsgType"] = "success";
            }
            else
            {
                TempData["Message"] = "FAQ could not be created.";
                TempData["MsgType"] = "danger";
            }
            return RedirectToAction("Faq");
        }
        #endregion
    }
}
using C300.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RP.SOI.DotNet.Utils;
using System.Data;

namespace C300.Controllers
{
    public class FaqController : Controller
    {
        #region Display FAQ list
        public IActionResult Faq()
        {
            List<Faqmodel> list = DBUtl.GetList<Faqmodel>("SELECT * FROM FAQ");
            return View(list);
        }
        #endregion

        #region FAQ description
        public IActionResult FaqDesc(int id)
        {
            List<Faqmodel> list = DBUtl.GetList<Faqmodel>(
                "SELECT * FROM FAQ WHERE FaqID={0}", id);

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
        public IActionResult Edit(int id)
        {
            string sql = "SELECT * FROM FAQ WHERE FaqID={0}";
            List<Faqmodel> list = DBUtl.GetList<Faqmodel>(sql, id);
            if (list.Count == 1)
            {
                return View(list[0]);
            }
            else
            {
                TempData["Message"] = "FAQ not found";
                TempData["MsgType"] = "warning";
                return RedirectToAction("Faq");
            }
        }
        #endregion

        #region Edit FAQ post
        [Authorize(Roles = "admin")]
        [HttpPost]
        public IActionResult Edit(Faqmodel faq)
        {
            if (!ModelState.IsValid)
            {
                TempData["Message"] = "Invalid Input";
                TempData["MsgType"] = "warning";
                return View("Edit", faq);
            }

            string update = "UPDATE FAQ SET FaqTitle='{1}', FaqAnswer='{2}' WHERE FaqID={0}";
            int res = DBUtl.ExecSQL(update, faq.FaqID, faq.FaqTitle, faq.FaqAnswer);
            if (res == 1)
            {
                TempData["Message"] = "FAQ Updated";
                TempData["MsgType"] = "success";
            }
            else
            {
                TempData["Message"] = DBUtl.DB_Message;
                TempData["MsgType"] = "danger";
            }
            return RedirectToAction("Faq");
        }
        #endregion

        #region Delete FAQ
        [Authorize(Roles = "admin")]
        public IActionResult Delete(int id)
        {
            DataTable ds = DBUtl.GetTable("SELECT * FROM FAQ WHERE FaqID={0}", id);
            if (ds.Rows.Count != 1)
            {
                TempData["Message"] = "FAQ does not exist";
                TempData["MsgType"] = "warning";
            }
            else
            {
                int res = DBUtl.ExecSQL("DELETE FROM FAQ WHERE FaqID={0}", id);
                if (res == 1)
                {
                    TempData["Message"] = "FAQ Deleted";
                    TempData["MsgType"] = "success";
                }
                else
                {
                    TempData["Message"] = DBUtl.DB_Message;
                    TempData["MsgType"] = "danger";
                }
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
        public IActionResult Create(Faqmodel faq)
        {
            if (!ModelState.IsValid)
            {
                TempData["Message"] = "Invalid Input";
                TempData["MsgType"] = "warning";
                return View(faq);
            }

            string insert = "INSERT INTO FAQ(FaqTitle, FaqDescription, FaqAnswer) VALUES('{0}', '{1}', '{2}')";
            int res = DBUtl.ExecSQL(insert, faq.FaqTitle, faq.FaqDescription ?? "", faq.FaqAnswer);
            if (res == 1)
            {
                TempData["Message"] = "FAQ Created";
                TempData["MsgType"] = "success";
            }
            else
            {
                TempData["Message"] = DBUtl.DB_Message;
                TempData["MsgType"] = "danger";
            }
            return RedirectToAction("Faq");
        }
        #endregion
    }
}

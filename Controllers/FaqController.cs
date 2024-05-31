using C300.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Data;
using System.Net.Sockets;
using RP.SOI.DotNet.Utils;
using System;
using System.Collections;

namespace C300.Controllers
{
    public class FaqController : Controller
    {

        #region display faq
        public IActionResult faq()
        {
            List<Faqmodel> list = DBUtl.GetList<Faqmodel>(
               @"Select * FROM FAQ");

            return View(list);
        }
        #endregion

        #region faq description
        public IActionResult FaqDesc(int id)
        {
            int i = 0;

            while (i <= id)
            {
                if (id.Equals(i))
                {
                    List<Faqmodel> list = DBUtl.GetList<Faqmodel>(
                 @"Select * FROM FAQ WHERE FaqID = " + i + " ");
                    return View(list);
                }
                i++;
            }

            return View();
        }
        #endregion

        #region edit description view

        [Authorize(Roles = "admin")]
        public IActionResult Edit(int id)
        {
            string sql = @"SELECT * FROM Faq WHERE FaqID ='{0}' ";
            List<Faqmodel> list = DBUtl.GetList<Faqmodel>(sql, id);
            if (list.Count == 1)
            {
                return View(list[0]);
            }
            else
            {
                TempData["Message"] = "Ticket not found";
                TempData["MsgType"] = "warning";
                return View("Faq");
            }

        }
        #endregion



        #region edit description desc
        [Authorize(Roles = "admin")]
        [HttpPost]
        public IActionResult Edit(Faqmodel faq)
        {
            if (!ModelState.IsValid)
            {
                TempData["Message"] = "Invalid Input";
                TempData["MsgType"] = "warning";
                return View("Edit");
            }
            else
            {
                string update = @"UPDATE FAQ SET FaqTitle='{1}', FaqAnswer='{2}' WHERE FaqID='{0}' ";
                int res = DBUtl.ExecSQL(update, faq.FaqID, faq.FaqTitle, faq.FaqAnswer);
                if (res == 1)
                {
                    TempData["Message"] = "Faq Updated";
                    TempData["MsgType"] = "success";
                }
                else
                {
                    TempData["Message"] = "Edit Fail";
                    TempData["MsgType"] = "danger";
                }
                return RedirectToAction("Faq");
            }
        }
        #endregion


        #region delete faq
        [Authorize(Roles = "admin")]
        public IActionResult Delete(int id)
        {
            string select = @"SELECT * FROM FAQ WHERE FaqID={0}";
            DataTable ds = DBUtl.GetTable(select, id);
            if (ds.Rows.Count != 1)
            {
                TempData["Message"] = "FAQ does not exist";
                TempData["MsgType"] = "warning";
            }
            else
            {
                string delete = "DELETE FROM FAQ WHERE FaqID={0}";
                int res = DBUtl.ExecSQL(delete, id);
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

        #region create view
        public IActionResult Create()
        {
            return View();

        }
        #endregion

        #region create post
        [HttpPost]
        public IActionResult Create(Faqmodel faq)
        {
                string insert = @"INSERT INTO Faq(FaqTitle, FaqAnswer) VALUES
                              ('{0}', '{1}')";


                int res = DBUtl.ExecSQL(insert, faq.FaqTitle, faq.FaqAnswer);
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
    }
    #endregion

}

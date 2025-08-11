using System;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Mvc;
using Tarea_3.EF;

namespace Tarea_3.Controllers
{
    public class AbonosController : Controller
    {
        private readonly PracticaS12Entities db = new PracticaS12Entities();

       
        [HttpGet]
        public ActionResult Registro(long? id) 
        {
            var pendientes = db.Principal
                               .Where(p => p.Estado == "Pendiente")
                               .OrderBy(p => p.Id_Compra)
                               .Select(p => new { p.Id_Compra, Texto = p.Id_Compra + " - " + p.Descripcion })
                               .ToList();

            ViewBag.Id_Compra = new SelectList(pendientes, "Id_Compra", "Texto", id);
            return View();
        }

        // GET AJAX
        [HttpGet]
        public ActionResult GetSaldo(string id)
        {
           
            var sel = (id ?? "").Trim();
            if (sel.StartsWith("[")) sel = sel.Trim('[', ']', '"').Split(',').FirstOrDefault() ?? "";
            if (!long.TryParse(sel, out var idCompra))
                return Json(new { ok = false, msg = "Selección inválida" }, JsonRequestBehavior.AllowGet);

            var compra = db.Principal.FirstOrDefault(p => p.Id_Compra == idCompra);
            if (compra == null)
                return Json(new { ok = false, msg = "Compra no encontrada" }, JsonRequestBehavior.AllowGet);

            return Json(new { ok = true, saldo = compra.Saldo, descripcion = compra.Descripcion }, JsonRequestBehavior.AllowGet);
        }

        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Registro(long Id_Compra, string MontoAbono) 
        {
            
            var raw = (MontoAbono ?? "").Trim().Replace(" ", "");
            if (raw.Contains(",") && raw.Contains("."))
            {
                int lastComma = raw.LastIndexOf(',');
                int lastDot = raw.LastIndexOf('.');
                char decSep = lastComma > lastDot ? ',' : '.';
                raw = Regex.Replace(raw, decSep == ',' ? @"\." : @",", "");
                raw = raw.Replace(decSep, '.');
            }
            else
            {
                raw = raw.Replace(".", "");
                raw = raw.Replace(",", ".");
            }

            if (!decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out var monto) || monto <= 0)
            {
                TempData["Error"] = "El abono debe ser mayor a 0 y con un formato válido porfavor";
                return RedirectToAction("Registro");
            }

            var compra = db.Principal.FirstOrDefault(p => p.Id_Compra == Id_Compra);
            if (compra == null) { TempData["Error"] = "La compra no existe."; return RedirectToAction("Registro"); }
            if (compra.Estado != "Pendiente") { TempData["Error"] = "Solo se puede abonar a Pendiente"; return RedirectToAction("Registro"); }
            if (monto > compra.Saldo) { TempData["Error"] = "El abono no puede ser mayor al saldo anterior"; return RedirectToAction("Registro"); }
           
            var abono = new Abonos { Id_Compra = Id_Compra, Monto = Math.Round(monto, 2), Fecha = DateTime.Now };
            db.Abonos.Add(abono);

            
            compra.Saldo -= monto;
            if (compra.Saldo <= 0) { compra.Saldo = 0; compra.Estado = "Cancelado"; }

            db.SaveChanges();
            TempData["Ok"] = "Abono registrado correctamente";
            return RedirectToAction("Index", "Consultas");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}

using System.Linq;
using System.Web.Mvc;
using Tarea_3.EF;

namespace Tarea_3.Controllers
{
    public class ConsultasController : Controller
    {
        private PracticaS12Entities db = new PracticaS12Entities();

        
        public ActionResult Index()
        {
            var compras = db.Principal
                            .OrderBy(p => p.Estado == "Pendiente" ? 0 : 1)
                            .ThenBy(p => p.Id_Compra)
                            .ToList();
            return View(compras);
        }
    }
}

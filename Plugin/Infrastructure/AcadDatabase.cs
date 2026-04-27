using System;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;

namespace AcadPlugin.Infrastructure
{
    public class AcadDatabase : IAcadDatabase
    {
        private readonly Document _document;

        public AcadDatabase()
        {
            _document = Application.DocumentManager.MdiActiveDocument;
            if (_document == null)
                throw new InvalidOperationException("Активный документ AutoCAD не найден.");
        }

        public Database Database => _document.Database;
        public Editor Editor => _document.Editor;
        public Document Document => _document;
    }
}

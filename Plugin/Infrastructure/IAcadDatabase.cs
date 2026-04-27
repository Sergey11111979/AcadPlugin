using System;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.ApplicationServices;

namespace AcadPlugin.Infrastructure
{
    public interface IAcadDatabase
    {
        Database Database { get; }
        Editor Editor { get; }
        Document Document { get; }
    }
}

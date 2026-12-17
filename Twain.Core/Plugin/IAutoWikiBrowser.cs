/*
Copyright (C) 2007 Martin Richards
(C) 2007 Stephen Kennedy (Kingboyk) http://www.sdk-software.com/

This program is free software; you can redistribute it and/or modify
it under the terms of the GNU General Public License as published by
the Free Software Foundation; either version 2 of the License, or
(at your option) any later version.

This program is distributed in the hope that it will be useful,
but WITHOUT ANY WARRANTY; without even the implied warranty of
MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
GNU General Public License for more details.

You should have received a copy of the GNU General Public License
along with this program; if not, write to the Free Software
Foundation, Inc., 51 Franklin St, Fifth Floor, Boston, MA  02110-1301  USA
*/

using Twain.Core.Logging;
using Twain.Core.Parse;

namespace Twain.Core.Plugin;

public interface IAutoWikiBrowserForm
{
    Session TheSession { get; }

}

/// <summary>
/// This interface allows plugins to manipulate AWB UI elements. Members can be added without breaking plugins,
/// since plugins use but don't implement the interface. Removing members is to be avoided if at all possible.
/// </summary>
[CLSCompliant(true)]
public interface IAutoWikiBrowser : IAutoWikiBrowserForm
{
    /// <summary>
    /// Returns a reference to a Twain.Core.Logging.TraceManager class which handles AWB's logging. This object also implements the IMyTraceListener interface. Plugin authors can use this reference to write to all active loggers, including the AWB Log tab and logfiles.
    /// </summary>
    TraceManager TraceManager { get; } // implements IMyTraceListener
    bool SkipNoChanges { get; set; }
    Parse.FindandReplace FindandReplace { get; }
    TemplateSubstitutionProcessor SubstTemplates { get; }
    string CustomModule { get; }
}
Option Strict On
Imports System
Imports System.Collections
Imports System.Xml
Namespace SolidCraft.Core
' The shell may append this element to its settings document.
Public Class GagSettings
 Public Shared Sub Write(ByVal writer As XmlWriter, ByVal security As SecurityState, ByVal rules As CalvinRules)
  writer.WriteStartElement("gags")
  writer.WriteAttributeString("sp2", security.ServicePack2.ToString())
  writer.WriteAttributeString("firewall", security.FirewallOn.ToString())
  writer.WriteAttributeString("updates", security.UpdatesOn.ToString())
  writer.WriteAttributeString("monitoringOff", security.MonitoringOff.ToString())
  Dim tip As Object
  For Each tip In rules.DisabledTips.Keys
   writer.WriteElementString("disabledTip", CStr(tip))
  Next
  Dim update As Object
  For Each update In security.InstalledUpdates
   writer.WriteElementString("installedUpdate", CStr(update))
  Next
  writer.WriteEndElement()
 End Sub
 Public Shared Sub Read(ByVal element As XmlElement, ByVal security As SecurityState, ByVal rules As CalvinRules)
  security.ServicePack2 = element.GetAttribute("sp2") = "True"
  security.FirewallOn = element.GetAttribute("firewall") <> "False"
  security.UpdatesOn = element.GetAttribute("updates") = "True"
  security.MonitoringOff = element.GetAttribute("monitoringOff") = "True"
  Dim node As XmlNode
  For Each node In element.SelectNodes("disabledTip")
   rules.DisabledTips(node.InnerText) = True
  Next
  security.InstalledUpdates.Clear()
  For Each node In element.SelectNodes("installedUpdate")
   security.InstalledUpdates.Add(node.InnerText)
  Next
 End Sub
End Class
End Namespace

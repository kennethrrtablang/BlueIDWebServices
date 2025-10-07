<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="AODAHarness.aspx.cs" Inherits="BlueIDWebServices.AODAHarness" %>

<!DOCTYPE html>

<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
    <title></title>
    <style type="text/css">
        table tr td {
            vertical-align: top;
        }
    </style>
</head>
<body>
    <form id="form1" runat="server">
    <div>
        <table style="width: 100%;">
            <tr>
                <td style="width: 10px; white-space: nowrap;"><asp:Literal runat="server" ID="inputFile"></asp:Literal></td>
            </tr>
            <tr>
                <td>
                    <asp:TextBox ID="tbContents" runat="server" TextMode="MultiLine" Width="100%" Height="400px" />
                </td>
            </tr>
            <tr>
                <td>
                    <asp:Button ID="bProcess" runat="server" Text="Process" OnClick="bProcess_Click" />    
                </td>
            </tr>
            <tr>
                <td>
                    <asp:TextBox ID="txtResult" runat="server" TextMode="MultiLine" Width="100%" Height="50px"></asp:TextBox>
                </td>
            </tr>
        </table>        
    </div>
    </form>
</body>
</html>

<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="TestHarness.aspx.cs" Inherits="BlueIDWebServices.TestHarness" ValidateRequest="false"%>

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
                <td style="width: 10px; white-space: nowrap;">XML file contents:</td>
                <td>
                    <asp:TextBox ID="tbContents" runat="server" TextMode="MultiLine" Width="100%" Height="400px" />
                </td>
            </tr>
            <tr>
                <td></td>
                <td>
                    <asp:Button ID="bProcess" runat="server" Text="Process" OnClick="bProcess_Click" />    
                </td>
            </tr>
            <tr>
                <td></td>
                <td>
                    <asp:CheckBox ID="cbIsBatch" runat="server" Text="This is a batch process" />
                </td>
            </tr>
        </table>        

        <div style="border: solid 1px #787878; background-color: #F0F0F0; padding: 10px; margin: 20px;">
            <asp:Literal ID="lXElement" runat="server" />
        </div>
    </div>
    </form>
</body>
</html>

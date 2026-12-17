# NovaInvoice Desktop 2.1
Offline Windows billing by Novacraft Technology. The current application is in **desktop/**. It uses C# and Windows Forms with the Windows .NET Framework 4.8. No browser, web server or internet connection is needed for billing.

## Installation
Extract the Windows desktop artifact from a successful [Windows build](https://github.com/shivam100-coder/novainvoice/actions/workflows/desktop.yml). Run NovaInvoice-Desktop-Setup-2.1.exe. The unsigned per-user setup creates Start and Desktop shortcuts. Use Windows Settings > Apps > NovaInvoice Desktop to remove it. Local records remain on the PC.

## First invoice
1. Save your business details and choose a logo. The blue and green N identifies the application. Your own logo appears on the invoice.
2. Enter the customer, billing and shipping address. Type your first item in the grid. Use Add item for extra lines or after choosing a catalogue entry. Enter decimal quantities with a dot. Select the tax mode and split manually. Amounts use INR. Charges are added after tax.
3. Choose A4, A5, Letter, 80mm or 58mm. Save & preview issues the invoice. Print opens the Windows printer dialog. Save PDF exports an image-based PDF directly, even without a printer. Save the invoice separately to add it to the sales register. Match thermal paper with the driver. Check print preview first. Long bills continue on extra pages.
4. Use Sales register to edit the cumulative amount received, copy a bill or export the filtered records. Only saved invoices persist. Drafts are in memory.

## Data and migration
The per-user data file is %LOCALAPPDATA%\\Novacraft\\NovaInvoiceDesktop\\Invoices.json. One previous version is kept alongside it. Use Backup & restore to save regular private copies on another drive. Files are unencrypted. Do not commit backups. Use one Windows session at a time.

If you have data in the earlier Edge version, use Backup & restore there to export JSON before uninstalling. In Desktop select Restore / import v1. This replaces the active database and saves a local pre-restore copy. Compare totals and the next number after importing.

No stock ledger, online GST filing, IRN service, multi-user sync or immutable audit trail is included. Confirm your business-specific invoice requirements before issuing live bills.

## Build
On Windows x64 with .NET Framework 4.8 and Inno Setup 6, run desktop/build.ps1 in Windows PowerShell, then compile desktop/setup.iss with ISCC. The build runs the desktop self-tests before packaging. The old root HTML and build.sh are for the legacy Edge version only.

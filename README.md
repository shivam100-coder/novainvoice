# NovaInvoice 1.0
Offline single-business billing tool by Novacraft Technology for Windows x64 with Microsoft Edge.

Run NovaInvoice-Setup-x64.exe and confirm installation. Launch from Start or Desktop using the same Windows account and Edge profile. Set the company name, logo, address and payment details. First invoice is 101. Select customer suggestions or enter a new name. Product names are the catalogue keys. Check the tax mode, place of supply and tax split manually. Discounts apply before tax extraction/calculation. Other charges are added after tax. Use Edit in Sales register to update the cumulative amount received. Copy starts a new bill.

Choose Print / PDF, match the paper size in the printer driver, turn off browser headers and footers and check the preview. Large bills can span pages. For PDF choose Save as PDF.

## Protect your records
Data is in localStorage in the Edge profile. Space is limited and this is single-user software. Use one window at a time. Export private JSON backups regularly to a separate drive and before clearing browsing data or uninstalling. Restore replaces the current database. CSV is for reporting only. Do not upload customer backups here. This version has no cloud sync, GST filing, IRN integration or immutable audit log.

Close NovaInvoice and choose Windows Settings > Apps > NovaInvoice > Uninstall. Edge data stays in the profile. The uninstaller itself remains in %LOCALAPPDATA%\NovacraftNovaInvoice and may be deleted afterwards.

## Build and checks
On Linux x86-64 with GCC and GNU binutils supporting i386pep, run `bash build.sh`, then `node check.js`. The setup is unsigned. The application is embedded in the EXE. Opening index.html separately creates a separate data store. Optional print smoke tests use Python with Playwright, Chromium and PyMuPDF.

typedef unsigned short W;
typedef void *H;
typedef unsigned int D;
extern int SHGetFolderPathW(H,int,H,D,W*);
extern long long ShellExecuteW(H,W*,W*,W*,W*,int);
extern int MessageBoxW(H,W*,W*,D);
extern void ExitProcess(D);
extern W *lstrcatW(W*,const W*),*lstrcpyW(W*,const W*),*GetCommandLineW(void);
extern int lstrlenW(W*),CreateDirectoryW(W*,H),DeleteFileW(W*),RemoveDirectoryW(W*),CopyFileW(W*,W*,int);
extern D GetModuleFileNameW(H,W*,D);
extern H CreateFileW(W*,D,D,H,D,D,H);
extern int WriteFile(H,const void*,D,D*,H),CloseHandle(H);
extern int RegCreateKeyW(H,W*,H*),RegSetValueExW(H,W*,D,D,W*,D),RegDeleteKeyW(H,W*),RegCloseKey(H);
extern const char html[],endhtml[];
__asm__(".section .rodata\nhtml:\n.incbin \"index.html\"\nendhtml:\n.text");
static W dir[512],file[512],program[512],desktop[512],self[512],un[512],cmd[1200],args[1200];
#define HKCU ((H)-2147483647LL)
#define key L"Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\NovacraftNovaInvoice"
#define name L"NovaInvoice"
#define cat lstrcatW
#define cp lstrcpyW
static H reg;
static void fail(){MessageBoxW(0,L"Operation failed. Check folder permissions and close NovaInvoice before retrying.",name,16);ExitProcess(1);}
static void value(W*k,W*v){if(RegSetValueExW(reg,k,0,1,v,(lstrlenW(v)+1)*2))fail();}
void start(){
 if(SHGetFolderPathW(0,28,0,0,dir)||SHGetFolderPathW(0,2,0,0,program)||SHGetFolderPathW(0,16,0,0,desktop)||!GetModuleFileNameW(0,self,510)) fail();
 cat(dir,L"\\NovacraftNovaInvoice");
 cat(cp(file,dir),L"\\index.html");
 cat(cp(un,dir),L"\\Uninstall.exe");
 cat(program,L"\\NovaInvoice.exe");cat(desktop,L"\\NovaInvoice.exe");
 W*p=GetCommandLineW();
 int q=0;
 while(*p){if(*p==34)q=!q;if(!q&&*p==32)break;p++;}
 while(*p==32)p++;
 if(*p=='/'&&p[1]=='r'){
 if(MessageBoxW(0,L"Remove NovaInvoice? Export a backup first. Edge data will be retained.",name,36)==6){
 DeleteFileW(program);DeleteFileW(desktop);DeleteFileW(file);
 RegDeleteKeyW(HKCU,key);
 MessageBoxW(0,L"Removed. You can now delete the remaining Uninstall.exe in the app folder.",name,64);
 }
 ExitProcess(0);
 }
 int launch=1;
 for(int i=0;self[i]||program[i];i++)if(self[i]!=program[i]){launch=0;break;}
 if(!launch){launch=1;for(int i=0;self[i]||desktop[i];i++)if(self[i]!=desktop[i]){launch=0;break;}}
 if(!launch){
 if(MessageBoxW(0,L"Install NovaInvoice for this Windows account? Adds Desktop and Start menu launchers. Microsoft Edge is required.",name,36)!=6)ExitProcess(0);
 CreateDirectoryW(dir,0);
 H f=CreateFileW(file,0x40000000,0,0,2,128,0);D written=0,len=endhtml-html;
 if(f==(H)-1||!WriteFile(f,html,len,&written,0)||written!=len)fail();
 CloseHandle(f);
 if(!CopyFileW(self,un,0)||!CopyFileW(self,program,0)||!CopyFileW(self,desktop,0))fail();
 if(RegCreateKeyW(HKCU,key,&reg))fail();
 value(L"DisplayName",name);value(L"DisplayVersion",L"1.0");value(L"Publisher",L"Novacraft Technology");
 cat(cat(cp(cmd,L"\""),un),L"\" /remove");
 value(L"UninstallString",cmd);RegCloseKey(reg);
 }
 cp(args,L"--app=\"file:///");
 for(int i=0;file[i];i++){W pair[2]={file[i]=='\\'?'/':file[i],0};cat(args,file[i]=='#'?L"%23":file[i]=='%'?L"%25":pair);}
 cat(args,L"\"");
 if(ShellExecuteW(0,L"open",L"msedge.exe",args,dir,1)<=32)MessageBoxW(0,L"Microsoft Edge is required to launch NovaInvoice.",name,16);
 ExitProcess(0);
}

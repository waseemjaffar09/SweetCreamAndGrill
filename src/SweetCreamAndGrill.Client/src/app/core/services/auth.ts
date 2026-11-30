import { HttpClient,HttpContext,HttpContextToken,HttpHeaders } from '@angular/common/http';
import { computed,inject,Injectable,PLATFORM_ID,signal } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { Router } from '@angular/router';
import { firstValueFrom,Subject } from 'rxjs';
import { CONFIG } from '../config';
import { Profile,Registration,Session } from '../models/contracts';
export const SILENT=new HttpContextToken(()=>false);
export const ANONYMOUS=new HttpContextToken(()=>false);
export const MANUAL_CSRF=new HttpContextToken(()=>false);
@Injectable({providedIn:'root'})
export class AuthState {
  private readonly current=signal<Session|null>(null);
  readonly initialized=signal(false);readonly isInitializing=computed(()=>!this.initialized());readonly ended=new Subject<void>();
  readonly token=computed(()=>this.current()?.accessToken??null);readonly expiration=computed(()=>this.current()?.expiresAtUtc??null);readonly user=computed(()=>this.current()?.user??null);
  readonly roles=computed(()=>this.user()?.roles??[]);readonly isAuthenticated=computed(()=>!!this.user()?.isActive);readonly isAdmin=computed(()=>this.roles().includes('Admin'));readonly isStaff=computed(()=>this.roles().includes('Staff'));readonly isCustomer=computed(()=>this.roles().includes('Customer'));readonly canAccessAdmin=computed(()=>this.isAuthenticated()&&(this.isAdmin()||this.isStaff()));
  set(s:Session|null){if(this.current() && this.user()?.id!==s?.user.id)this.ended.next();this.current.set(s)}
}
@Injectable({providedIn:'root'})
export class AuthService {
  private http=inject(HttpClient);private state=inject(AuthState);private router=inject(Router);private base=inject(CONFIG).api+'/auth';private browser=isPlatformBrowser(inject(PLATFORM_ID));
  private init?:Promise<void>;private flight?:Promise<boolean>;private generation=0;private channel=this.browser && typeof BroadcastChannel!=='undefined'?new BroadcastChannel('scg-session'):null;
  constructor(){this.channel?.addEventListener('message',e=>{if(e.data==='clear')this.clear(false)})}
  private clear(notify:boolean){this.generation++;const had=this.state.isAuthenticated();this.state.set(null);if(notify)this.channel?.postMessage('clear');if(had && /^\/(admin|account)(\/|$)/.test(this.router.url))void this.router.navigateByUrl(this.router.url.startsWith('/admin')?'/admin/login':'/auth/login')}
  private opts(){return {context:new HttpContext().set(SILENT,true).set(ANONYMOUS,true).set(MANUAL_CSRF,true),transferCache:false as const}}
  private serial<T>(work:()=>Promise<T>){return navigator.locks?navigator.locks.request('scg-auth-cookie',work):work()}
  initialize(){return this.init??=(async()=>{try{if(this.browser)await this.refresh()}finally{this.state.initialized.set(true)}})()}
  refresh():Promise<boolean>{if(!this.browser)return Promise.resolve(false);return this.flight??=this.serial(async()=>{const generation=this.generation;try{const opts=this.opts();const csrf=await firstValueFrom(this.http.get<{requestToken:string}>(this.base+'/csrf',opts));const s=await firstValueFrom(this.http.post<Session>(this.base+'/refresh',{}, {...opts,headers:new HttpHeaders({'X-CSRF-TOKEN':csrf.requestToken})}));if(generation!==this.generation)return false;this.state.set(s);return true}catch{if(generation===this.generation)this.clear(false);return false}}).finally(()=>{this.flight=undefined})}
  register(input:Registration){return this.http.post<void>(this.base+'/register',input,this.opts())}
  login(email:string,password:string){return this.serial(async()=>{const s=await firstValueFrom(this.http.post<Session>(this.base+'/login',{email,password},this.opts()));this.channel?.postMessage('clear');this.generation++;this.state.set(s)})}
  me(){return this.http.get<Profile>(this.base+'/me',{transferCache:false})}
  async logout(){await this.serial(async()=>{try{await firstValueFrom(this.http.post<void>(this.base+'/logout',{}))}finally{this.clear(true)}})}
  async changePassword(currentPassword:string,newPassword:string,confirmPassword:string){
    const owner=this.state.user()?.id;
    await this.serial(async()=>{
      if(!owner||owner!==this.state.user()?.id)throw new Error('Session changed.');
      await firstValueFrom(this.http.post<void>(this.base+'/change-password',{currentPassword,newPassword,confirmPassword},{context:new HttpContext().set(SILENT,true),transferCache:false}));
      this.clear(true);
    });
  }
}

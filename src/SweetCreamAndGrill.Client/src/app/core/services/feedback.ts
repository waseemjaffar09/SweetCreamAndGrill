import { HttpErrorResponse } from '@angular/common/http';
import { computed,inject,Injectable,Injector,signal } from '@angular/core';
import { Problem } from '../models/contracts';
@Injectable({providedIn:'root'})export class LoadingStore {private count=signal(0);readonly active=computed(()=>this.count()>0);begin(){this.count.update(n=>n+1)}end(){this.count.update(n=>n-1)}}
const messages:Record<number,string>={0:'Cannot reach the server.',400:'Check the information you entered.',401:'Sign in to continue.',403:'You do not have access to this action.',404:'This resource was not found.',409:'The information has changed. Refresh and review it.',429:'Too many requests. Please wait before trying again.',503:'This service is temporarily unavailable.'};
export function normalize(e:HttpErrorResponse):Problem {const b:Record<string,unknown>=typeof e.error==='object' && e.error!==null?e.error:{};const text=(k:string)=>typeof b[k]==='string'?b[k] as string:undefined;const errors:Record<string,string[]>={};if(e.status===400 && b['errors'] && typeof b['errors']==='object')for(const [k,v] of Object.entries(b['errors']))if(Array.isArray(v))errors[k]=v.filter((x):x is string=>typeof x==='string');return {status:e.status,detail:messages[e.status]??'Something went wrong. Please try again later.',errors,type:text('type'),title:e.status<500?text('title'):undefined,instance:text('instance'),traceId:text('traceId'),correlationId:e.headers.get('X-Correlation-ID')??text('correlationId')}}
@Injectable({providedIn:'root'})export class Notifications {
  private injector=inject(Injector);private last='';private at=0;
  async show(kind:'success'|'error'|'warning'|'info',message:string){
    const label={success:'✓ Success',error:'! Error',warning:'! Warning',info:'ⓘ Information'}[kind],text=`${label}: ${message}`;
    if(this.last===text && Date.now()-this.at<4000)return;
    this.last=text;this.at=Date.now();
    const {MatSnackBar}=await import('@angular/material/snack-bar');
    this.injector.get(MatSnackBar).open(text,'Dismiss',{duration:6000,politeness:kind==='error'?'assertive':'polite',panelClass:`notice-${kind}`});
  }
}

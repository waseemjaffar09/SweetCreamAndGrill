import { HttpClient,HttpContext } from '@angular/common/http';
import { inject,Injectable,signal } from '@angular/core';
import { catchError,finalize,forkJoin,of } from 'rxjs';
import { Availability,Restaurant,Schedule } from '../models/contracts';
import { CONFIG } from '../config';
import { ANONYMOUS,SILENT } from './auth';
@Injectable({providedIn:'root'})export class RestaurantContext {
  private http=inject(HttpClient);private base=inject(CONFIG).api+'/restaurant';private started=false;
  readonly info=signal<Restaurant|null>(null);readonly availability=signal<Availability|null>(null);readonly hours=signal<Schedule|null>(null);readonly loading=signal(false);readonly unavailable=signal(false);
  load(retry=false){if(this.loading()||this.started&&!retry)return;this.started=true;this.loading.set(true);this.unavailable.set(false);const get=<T>(path:string)=>this.http.get<T>(this.base+path,{context:new HttpContext().set(SILENT,true).set(ANONYMOUS,true)}).pipe(catchError(()=>{this.unavailable.set(true);return of(null)}));forkJoin({info:get<Restaurant>(''),hours:get<Schedule>('/opening-hours'),availability:get<Availability>('/availability')}).pipe(finalize(()=>this.loading.set(false))).subscribe(x=>{this.info.set(x.info);this.hours.set(x.hours);this.availability.set(x.availability)})}
}
export { CartStore as CartIndicator } from './cart';

import {HttpClient,HttpContext} from '@angular/common/http';
import {isPlatformBrowser} from '@angular/common';
import {Injectable,PLATFORM_ID,computed,effect,inject,signal,untracked} from '@angular/core';
import {firstValueFrom} from 'rxjs';
import {CONFIG} from '../config';
import {Basket,ItemInput} from '../models/basket';
import {AuthState,SILENT} from './auth';
export const statusOf=(e:unknown)=>typeof e==='object'&&e!==null&&'status' in e?Number(e.status):-1;
@Injectable({providedIn:'root'})
export class CartStore {
  private http=inject(HttpClient);private auth=inject(AuthState);private url=inject(CONFIG).api+'/cart';private browser=isPlatformBrowser(inject(PLATFORM_ID));
  private snapshot=signal<{owner:string|null;basket:Basket}|null>(null);readonly owner=computed(()=>this.auth.user()?.id??null);
  readonly current=computed(()=>this.snapshot()?.owner===this.owner()?this.snapshot()?.basket??null:null);
  readonly count=computed(()=>this.current()?.totalItemCount??null);readonly busy=signal(false);readonly loading=signal(false);readonly error=signal('');private seq=0;
  constructor(){effect(()=>{const owner=this.owner();if(this.browser&&this.auth.initialized())untracked(()=>{this.snapshot.set(null);void this.restore(owner);});});}
  private options(version?:string){return {context:new HttpContext().set(SILENT,true),transferCache:false as const,headers:version?{'If-Match':`"${version}"`}:undefined};}
  readonly activeItem=signal<string|null>(null);
  async ensure(){if(this.current())return this.current();if(!this.browser||!this.auth.initialized()||this.loading()||this.busy())return null;const owner=this.owner();this.busy.set(true);try{const basket=await firstValueFrom(this.http.post<Basket>(this.url,{},this.options()));if(owner!==this.owner())return null;++this.seq;this.snapshot.set({owner,basket});return basket;}catch{if(owner===this.owner())await this.restore(owner);return null;}finally{this.busy.set(false);}}
  private async change(method:string,path:string,body:unknown=null,item:string|null=null){
    const owner=this.owner(),cart=this.current();
    if(!this.browser||!this.auth.initialized()||this.busy()||(!cart&&path!=='merge'))return null;
    this.busy.set(true);this.activeItem.set(item);this.error.set('');++this.seq;this.loading.set(false);
    try{
      const saved=await firstValueFrom(this.http.request<Basket>(method,`${this.url}/${path}`,{...this.options(cart?.concurrencyVersion),body}));
      if(owner!==this.owner())return null;
      ++this.seq;this.loading.set(false);this.snapshot.set({owner,basket:saved});return saved;
    }catch(e){
      if(owner===this.owner()){
        await this.restore(owner);
        const fields=Object.values((e as {errors?:Record<string,string[]>}).errors??{}).flat().join(' ');
        if(owner===this.owner())this.error.set(statusOf(e)===409?'Basket changed. Review the refreshed prices and selections.':statusOf(e)>=400&&statusOf(e)<500?fields||(e as {detail?:string}).detail||'Basket change was declined.':'Change not confirmed. Check your basket before trying again.');
      }
      return null;
    }finally{this.activeItem.set(null);this.busy.set(false);}
  }
  quantity(id:string,n:number){return n===0?this.remove(id):Number.isInteger(n)&&n>0&&n<=1000?this.change('PATCH',`items/${encodeURIComponent(id)}/quantity`,{quantity:n},id):null;}
  remove(id:string){return this.change('DELETE',`items/${encodeURIComponent(id)}`,null,id);}
  clear(){return this.change('DELETE','items');}
  coupon(code:string|null){return code===null?this.change('DELETE','coupons'):this.change('POST','coupons',{code});}
  validate(){return this.change('POST','validate');}
  accept(quoteId:string){return this.change('POST','accept-price-changes',{quoteId});}
  fulfillment(orderType:1|2,deliveryPostcode:string|null,requestedFulfillmentAtUtc:string|null){return this.change('PUT','fulfillment',{orderType,deliveryPostcode,requestedFulfillmentAtUtc});}
  async merge(){const owner=this.owner();if(!owner)return null;await this.restore(owner);return owner===this.owner()&&!this.error()?this.change('POST','merge'):null;}
  deliveryQuote(postcode:string,requestedFulfillmentAtUtc:string|null){return firstValueFrom(this.http.post<Basket>(this.url.replace(/\/cart$/,'/delivery/quote'),{postcode,requestedFulfillmentAtUtc},this.options(this.current()?.concurrencyVersion)));}
  async restore(owner=this.owner()){const seq=++this.seq;this.loading.set(true);this.error.set('');try{const basket=await firstValueFrom(this.http.get<Basket>(this.url,this.options()));if(seq===this.seq&&owner===this.owner())this.snapshot.set({owner,basket});}catch(e){if(seq===this.seq&&owner===this.owner()){this.snapshot.set(null);if(statusOf(e)!==404)this.error.set('Basket could not be loaded.');}}finally{if(seq===this.seq)this.loading.set(false);}}
  async save(input:ItemInput,owner:string|null,edit?:{id:string;version:string}){
    const check=()=>{if(!this.browser||!this.auth.initialized()||owner!==this.owner())throw Error('Session changed');};check();if(this.busy())throw Error('Basket busy');this.busy.set(true);++this.seq;this.loading.set(false);
    try{let basket=this.current();if(!basket&&!edit){basket=await firstValueFrom(this.http.post<Basket>(this.url,{},this.options()));check();this.snapshot.set({owner,basket});}
      if(!basket || (edit && (edit.version!==basket.concurrencyVersion || !basket.items.some(i=>i.cartItemId===edit.id))))throw {status:409};
      const opts=this.options(basket.concurrencyVersion);const saved=await firstValueFrom(edit?this.http.put<Basket>(`${this.url}/items/${encodeURIComponent(edit.id)}`,input,opts):this.http.post<Basket>(this.url+'/items',input,opts));
      check();++this.seq;this.loading.set(false);this.snapshot.set({owner,basket:saved});this.error.set('');
    }catch(e){if(owner===this.owner())await this.restore(owner);throw e;}finally{this.busy.set(false);}
  }
}

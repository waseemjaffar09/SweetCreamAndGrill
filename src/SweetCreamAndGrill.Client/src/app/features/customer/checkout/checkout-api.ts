import {HttpClient,HttpContext} from '@angular/common/http';
import {Injectable,inject} from '@angular/core';
import {firstValueFrom} from 'rxjs';
import {CONFIG} from '../../../core/config';
import {Line} from '../../../core/models/basket';
import {Address} from '../../../core/models/contracts';
import {AuthState,SILENT} from '../../../core/services/auth';
export interface Contact {firstName:string;lastName:string;email:string;phoneNumber:string}
export interface CheckoutInput {contact:Contact;orderType:1|2;paymentMethod:number;requestedFulfillmentAtUtc:string|null;deliveryAddress:Address|null;deliveryInstructions:string|null;customerNotes:string|null;savedAddressId:null}
export interface Preview {cartId:string;cartVersion:string;checkoutQuoteId:string|null;quoteExpiresAtUtc:string|null;items:Line[];subtotal:number;discountAmount:number;deliveryCharge:number|null;totalAmount:number|null;currencyCode:string;estimatedFulfillmentAtUtc:string|null;requestedFulfillmentAtUtc:string|null;validationIssues:{message:string}[];canPlaceOrder:boolean;hasPriceChanges:boolean}
import type {Order,OrderState,OrderSummary} from '../orders/order-models';
export type {Order} from '../orders/order-models';
export interface PaymentSession {payment:{status:number;resolution:string|null;expiresAtUtc:string|null};paymentIntentClientSecret:string|null;publishableKey:string|null;action:string|null}
interface Attempt {owner:string|null;key:string;body:{checkout:CheckoutInput;checkoutQuoteId:string}}
@Injectable({providedIn:'root'})export class CheckoutApi {private http=inject(HttpClient);private api=inject(CONFIG).api;private auth=inject(AuthState);private options={context:new HttpContext().set(SILENT,true),transferCache:false as const};private pending:Attempt|null=null;private placing=false;constructor(){this.auth.ended.subscribe(()=>{this.pending=null;this.draft=null;});}
 draft:{owner:string|null;cartId:string;values:Record<string,string>}|null=null;
 methods(){return firstValueFrom(this.http.get<number[]>(this.api+'/payments/methods',this.options));}
 preview(input:CheckoutInput){return firstValueFrom(this.http.post<Preview>(this.api+'/checkout/preview',input,this.options));}
 get attempt(){return this.pending?.owner===(this.auth.user()?.id??null)?this.pending:null;}
 async place(input?:CheckoutInput,id?:string){if(this.placing)throw Error('Submission in progress');let attempt=this.attempt;if(!attempt){if(!input||!id)throw Error('Quotation required');attempt={owner:this.auth.user()?.id??null,key:crypto.randomUUID(),body:{checkout:input,checkoutQuoteId:id}};this.pending=attempt;}this.placing=true;try{const order=await firstValueFrom(this.http.post<Order>(this.api+'/checkout/place-order',attempt.body,{...this.options,headers:{'Idempotency-Key':attempt.key}}));this.pending=null;this.draft=null;return order;}catch(e){const status=(e as {status?:number}).status;if(status&&[400,401,403,404,409,422].includes(status))this.pending=null;throw e;}finally{this.placing=false;}}
 order(id:string){return firstValueFrom(this.http.get<Order>(`${this.api}/orders/${encodeURIComponent(id)}`,this.options));}
 status(id:string){return firstValueFrom(this.http.get<OrderState>(`${this.api}/orders/${encodeURIComponent(id)}/status`,this.options));}
 history(params:Record<string,string|number>){return this.http.get<OrderSummary[]>(this.api+'/orders',{...this.options,params});}
 payment(id:string,action:'intent'|'retry'|'cancel'|'status'){const url=`${this.api}/orders/${encodeURIComponent(id)}/payments/${action}`;return firstValueFrom(action==='status'?this.http.get<PaymentSession>(url,this.options):this.http.post<PaymentSession>(url,{},this.options));}
}

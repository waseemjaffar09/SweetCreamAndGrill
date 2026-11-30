import { HttpClient, HttpContext } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { CONFIG } from '../../../core/config';
import { Page } from '../../../core/models/contracts';
import { ItemInput, Quote } from '../../../core/models/basket';
import { ANONYMOUS, SILENT } from '../../../core/services/auth';
import { CartStore } from '../../../core/services/cart';

export interface Summary {
  productId:string; categoryId:string; name:string; description:string|null; primaryImageUrl:string|null;
  primaryImageAltText:string|null; thumbnailUrl:string|null; basePrice:number; minimumPrice:number|null; maximumPrice:number|null;
  hasVariants:boolean; isFeatured:boolean; isOrderable:boolean; isCurrentlyAvailable:boolean; availabilityReason:string; availabilityMessage:string; currencyCode:string;
}
export interface Category { id:string; name:string; description:string|null; products:Summary[]; subcategories:Category[] }
export interface Menu { id:string; name:string; description:string|null; categories:Category[] }
export interface Warning { allergenId:string; name:string; mayContain:boolean }
export interface Option {modifierOptionId:string;name:string;description:string|null;additionalPrice:number;isDefault:boolean;isAvailable:boolean;allergens:Warning[]}
export interface Group {modifierGroupId:string;name:string;description:string|null;selectionType:1|2;minimumSelections:number;maximumSelections:number;options:Option[]}
export interface Details { product:Summary; categoryName:string; modifierGroups:Group[];variants:{id:string;name:string;description:string|null;price:number;isDefault:boolean;isAvailable:boolean}[];
  images:{id:string;imageUrl:string;altText:string|null}[]; allergens:Warning[]; allergenInformation:string }
export interface Coverage { normalizedPostcode:string|null; isValidPostcodeFormat:boolean; isWithinDeliveryArea:boolean; isDeliveryCurrentlyAvailable:boolean;
  configuredDeliveryCharge:number|null; minimumOrderAmount:number; freeDeliveryThreshold:number|null; estimatedDeliveryMinutes:number|null; customerMessage:string }
@Injectable({providedIn:'root'})
export class MenuApi {
  private http=inject(HttpClient); private base=inject(CONFIG).api;
  private options(){ return {context:new HttpContext().set(ANONYMOUS,true).set(SILENT,true)}; }
  private cart=inject(CartStore);
  private slot():Record<string,string|number>{const b=this.cart.current();return b?.requestedFulfillmentAtUtc&&b.orderType?{requested:b.requestedFulfillmentAtUtc,method:b.orderType}:{};}
  catalogue(){ return this.http.get<{menus:Menu[]}>(`${this.base}/menus`,{...this.options(),params:this.slot()}); }
  search(q:string,page:number){ return this.http.get<Page<Summary>>(`${this.base}/products/search`,{...this.options(),params:{...this.slot(),q,page,pageSize:16}}); }
  details(id:string){return this.http.get<Details>(`${this.base}/products/${encodeURIComponent(id)}`,{...this.options(),params:this.slot()});}
  validate(input:ItemInput){return this.http.post<Quote>(`${this.base}/products/${encodeURIComponent(input.productId)}/validate-customization`,input,this.options());}
  coverage(postcode:string){return this.http.post<Coverage>(`${this.base}/delivery/check-postcode`,{postcode},this.options());}
}
export function availability(p:Summary):string {
  switch(p.availabilityReason){
    case 'ProductUnavailable':return 'Sold out'; case 'MenuOutsideSchedule':case 'ProductOutsideSchedule':return 'Outside serving hours';
    case 'RequiredModifierUnavailable':return 'Required option unavailable'; case 'VariantsUnavailable':return 'Sizes unavailable';
    default:return p.isOrderable?'Available':p.availabilityMessage;
  }
}

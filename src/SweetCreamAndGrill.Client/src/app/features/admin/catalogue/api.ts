import {HttpClient,HttpContext} from '@angular/common/http';
import {Injectable,inject} from '@angular/core';
import {map} from 'rxjs';
import {CONFIG} from '../../../core/config';
import {SILENT} from '../../../core/services/auth';
import {Page,Problem} from '../../../core/models/contracts';
export type Kind='menus'|'categories'|'products'|'variants'|'images'|'modifier-groups'|'options'|'links'|'allergens'|'offers'|'coupons';
export interface Row {id:string;name?:string;slug?:string;description?:string|null;displayOrder?:number;menuId?:string;categoryId?:string;parentCategoryId?:string|null;isActive:boolean;isAvailable?:boolean;isFeatured?:boolean;isArchived?:boolean;isDefault?:boolean;isPrimary?:boolean;imageUrl?:string|null;altText?:string|null;basePrice?:number;price?:number;additionalPrice?:number;code?:string;groupName?:string;modifierGroupId?:string;updatedAtUtc?:string;version?:string;minimumSelections?:number;maximumSelections?:number;minimumSelectionsOverride?:number|null;maximumSelectionsOverride?:number|null;settings?:{name:string;offerType:number;discountType:number;discountValue:number};usageCount?:number;maximumUsageCount?:number|null;[key:string]:unknown}
export const title=(r:Row)=>r.name||r.settings?.name||r.groupName||r.code||r.altText||'Image';
export const paged=(kind:Kind)=>['products','modifier-groups','offers','coupons'].includes(kind);
export function problem(e:unknown){const p=e as Partial<Problem>;return p.status===409?'Conflict: the record changed or a dependency prevents this operation. Review the current record before retrying.':Object.values(p.errors??{}).flat().join(' ')||p.detail||'Request not confirmed. Refresh before retrying.';}
@Injectable({providedIn:'root'})export class CatalogueApi {private http=inject(HttpClient);private base=inject(CONFIG).api+'/admin/';private opts={context:new HttpContext().set(SILENT,true),transferCache:false as const};
 get<T>(path:string,params:Record<string,string|number>={}){return this.http.get<T>(this.base+path,{...this.opts,params});}
 list(path:string,kind:Kind,params:Record<string,string|number>={}){return paged(kind)?this.get<Page<Row>>(path,params):this.get<Row[]>(path,params).pipe(map(items=>({items,pageNumber:1,pageSize:items.length,totalPages:1,totalCount:items.length})));}
 write(method:'POST'|'PUT'|'PATCH'|'DELETE',path:string,body:unknown=null,revision?:string,version?:string){return this.http.request<{id?:string}|null>(method,this.base+path,{...this.opts,body,params:revision?{revision}:undefined,headers:version?{'If-Match':`"${version}"`}:undefined});}
 upload(path:string,replace:boolean,file:File){const data=new FormData();data.append('file',file);return this.http.request(replace?'PUT':'POST',this.base+path,{...this.opts,body:data,observe:'events',reportProgress:true});}}

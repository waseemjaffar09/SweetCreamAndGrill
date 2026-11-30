import { computed, effect, inject, Injectable, signal, untracked } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Subject, catchError, of, switchMap, timer } from 'rxjs';
import { Category, Menu, MenuApi, Summary } from './menu-api';
import { CartStore } from '../../../core/services/cart';

function flatten(nodes:Category[],depth=0):{category:Category;depth:number}[]{return nodes.flatMap(category=>[{category,depth},...flatten(category.subcategories,depth+1)]);}
@Injectable()
export class MenuStore {
  private api=inject(MenuApi);private reload=new Subject<void>();private queries=new Subject<{q:string;page:number}>();
  readonly menus=signal<Menu[]>([]);readonly selected=signal('');readonly active=signal('');readonly loading=signal(true);readonly error=signal('');
  readonly menu=computed(()=>this.menus().find(m=>m.id===this.selected()));readonly sections=computed(()=>flatten(this.menu()?.categories??[]));
  readonly featured=computed(()=>this.sections().flatMap(c=>c.category.products.filter(p=>p.isFeatured)));
  readonly term=signal('');readonly results=signal<Summary[]>([]);readonly searching=signal(false);readonly searchError=signal(false);readonly page=signal(0);readonly pages=signal(0);
  constructor(){
    this.reload.pipe(switchMap(()=>this.api.catalogue().pipe(catchError((e:unknown)=>{this.error.set(typeof e==='object'&&e!==null&&'status' in e&&e.status===404?'Restaurant catalogue is not configured.':'Could not load the menu. Please try again.');return of(null);}))),takeUntilDestroyed()).subscribe(data=>{this.menus.set(data?.menus??[]);this.select(this.menus()[0]?.id??'');this.loading.set(false);});
    this.queries.pipe(switchMap(({q,page})=>!q?of(null):timer(page===1?300:0).pipe(switchMap(()=>this.api.search(q,page)),catchError(()=>{this.searchError.set(true);return of(null);}))),takeUntilDestroyed()).subscribe(response=>{this.searching.set(false);if(response){this.results.update(previous=>response.pageNumber===1?response.items:[...previous,...response.items]);this.page.set(response.pageNumber);this.pages.set(response.totalPages);}});
    const cart=inject(CartStore),slot=computed(()=>{const b=cart.current();return b?.requestedFulfillmentAtUtc?`${b.orderType}:${b.requestedFulfillmentAtUtc}`:'';});
    effect(()=>{slot();untracked(()=>{this.load();if(this.term()){this.page.set(0);this.request();}});});
  }
  select(id:string){this.selected.set(id);this.active.set(this.sections()[0]?.category.id??'');}
  load(){this.loading.set(true);this.error.set('');this.reload.next();}
  search(value:string){const q=value.trim();if(q===this.term())return;this.term.set(q);this.results.set([]);this.page.set(0);this.pages.set(0);this.request();}
  request(){this.searchError.set(false);this.searching.set(!!this.term());this.queries.next({q:this.term(),page:this.page()+1});}
}

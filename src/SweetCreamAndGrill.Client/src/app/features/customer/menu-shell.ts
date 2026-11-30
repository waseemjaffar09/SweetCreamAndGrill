import { Component, ElementRef, PLATFORM_ID, afterRenderEffect, inject, viewChildren } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { LucideSearch, LucideX } from '@lucide/angular';
import {BasketSidebar} from './menu/basket-sidebar';
import { StatePanel } from '../../shared/components/feedback';
import { MenuStore } from './menu/menu-store';
import { ProductCard } from './menu/product-card';
import { RestaurantInfo } from './menu/restaurant-info';

@Component({imports:[RestaurantInfo,ProductCard,StatePanel,BasketSidebar,LucideX,LucideSearch],providers:[MenuStore],templateUrl:'./menu/menu-page.html',styleUrl:'./menu/menu-page.scss'})
export class MenuShell {
  readonly store=inject(MenuStore);
  private readonly sections=viewChildren<ElementRef<HTMLElement>>('section');
  private readonly links=viewChildren<ElementRef<HTMLButtonElement>>('link');
  private readonly browser=isPlatformBrowser(inject(PLATFORM_ID));
  constructor(){afterRenderEffect(cleanup=>{
    const nodes=this.sections().map(r=>r.nativeElement);if(!this.browser||typeof IntersectionObserver==='undefined'||!nodes.length)return;
    const visible=new Set<Element>();const observer=new IntersectionObserver(entries=>{
      for(const entry of entries){if(entry.isIntersecting)visible.add(entry.target);else visible.delete(entry.target);}
      const current=nodes.find(n=>visible.has(n)&&n===n.ownerDocument.activeElement)??nodes.find(n=>visible.has(n));if(current){this.store.active.set(current.id);const el=this.links().find(l=>l.nativeElement.dataset['category']===current.id)?.nativeElement;
        const nav=el?.parentElement;if(el&&nav&&nav.scrollWidth>nav.clientWidth){nav.scrollLeft+=el.getBoundingClientRect().left-nav.getBoundingClientRect().left-(nav.clientWidth-el.clientWidth)/2;}}
    },{rootMargin:'-90px 0px -35% 0px'});nodes.forEach(n=>observer.observe(n));cleanup(()=>observer.disconnect());});}
  jump(id:string){this.store.active.set(id);if(this.browser){const target=this.sections().find(s=>s.nativeElement.id===id)?.nativeElement;target?.focus({preventScroll:true});target?.scrollIntoView({block:'start'});}}
}

import {Component, computed, inject, input} from '@angular/core';
import {FooterContent,footerDefaults,footerUrl,externalUrl,platforms} from './footer-content';
import {RouterLink} from '@angular/router';
import {LucideClock, LucideMail, LucideMapPin, LucidePhone} from '@lucide/angular';
import {CONFIG} from '../core/config';
import {RestaurantContext} from '../core/services/restaurant';
import type {Schedule} from '../core/models/contracts';

@Component({selector:'scg-footer', imports:[RouterLink,LucideClock,LucideMail,LucideMapPin,LucidePhone], templateUrl:'./customer-footer.html', styleUrl:'./customer-footer.scss'})
export class CustomerFooter {
  readonly content=input<FooterContent>(footerDefaults());readonly safe=footerUrl;
  readonly links=computed(()=>this.content().links.filter(l=>l.active&&l.label.trim()&&footerUrl(l.destination)).sort((a,b)=>a.order-b.order));
  readonly socials=computed(()=>platforms.filter(p=>externalUrl(this.content().social[p])));
  readonly ctx=inject(RestaurantContext);
  readonly name=inject(CONFIG).name;
  readonly year=new Date().getFullYear();
  readonly days=['Sunday','Monday','Tuesday','Wednesday','Thursday','Friday','Saturday'];
  readonly week=[1,2,3,4,5,6,0];
  readonly address=computed(()=>{const a=this.ctx.info()?.address;return a?[a.addressLine1,a.addressLine2,a.city,a.county,a.postcode,a.countryCode].filter(Boolean).join(', '):'';});
  readonly calendar=computed(()=>this.days.map((_,day)=>this.ctx.hours()?.weekly.filter(w=>w.dayOfWeek===day).map(w=>this.period(w)).join(', ')||'Not listed'));
  readonly today=computed(()=>{
    const date=this.ctx.availability()?.currentLocalTime.slice(0,10),schedule=this.ctx.hours();
    if(!date||!schedule)return '';
    const special=schedule.special.filter(s=>s.date===date);
    if(special.length)return special.map(s=>this.period(s)).join(', ');
    return this.calendar()[new Date(date+'T00:00:00Z').getUTCDay()];
  });
  period(row:Schedule['weekly'][number]|Schedule['special'][number]){if(row.isClosed)return 'Closed';const a=row.openingTime,b=row.closingTime;return a&&b?`${a.slice(0,5)}–${b.slice(0,5)}${b<a?' (next day)':''}`:'Not supplied';}
}

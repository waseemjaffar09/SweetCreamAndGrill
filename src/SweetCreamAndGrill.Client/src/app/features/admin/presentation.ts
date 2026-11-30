import {Component,computed,input} from '@angular/core';
@Component({selector:'scg-admin-heading',template:`<div class="page-head"><div><h1>{{title()}}</h1>@if(description()){<p>{{description()}}</p>}</div><div class="page-actions"><ng-content/></div></div>`})
export class AdminPageHeader {readonly title=input.required<string>();readonly description=input('');}
@Component({selector:'scg-status',template:`<span [class]="'badge '+tone()">{{text()}}</span>`})
export class AdminStatusIndicator {readonly text=input.required<string>();readonly tone=computed(()=>{const s=this.text().toLowerCase();return ['active','open','available','paid','completed'].includes(s)?'good':['pending','preparing','unpaid','awaiting payment'].includes(s)?'warn':['sold out','cancelled','rejected','failed'].includes(s)?'bad':['accepted','processing','out for delivery','ready for collection'].includes(s)?'info':'';});}

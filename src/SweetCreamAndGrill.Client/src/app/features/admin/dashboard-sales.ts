import {Component,computed,input,signal} from '@angular/core';
import type {Report} from './portal-data';

const dayMs = 86_400_000;
const dateLabel = new Intl.DateTimeFormat('en-GB',{day:'numeric',month:'short',timeZone:'UTC'});
@Component({selector:'scg-sales-chart',template:`
  <div class="legend"><i></i> Daily gross order value · {{report().currency}}</div>
  <div class="chart"><div class="axis"><span>{{money(top())}}</span><span>{{money(top()/2)}}</span><span>{{money(0)}}</span></div>
    <div class="plot" [attr.tabindex]="hasData()?0:null" role="group" aria-label="Daily gross sales. Use left and right arrow keys to inspect dates."
      (pointermove)="inspect($event)" (pointerleave)="selected.set(null)" (focus)="selected.set(0)" (blur)="selected.set(null)" (keydown)="navigate($event)">
      <svg class="area" viewBox="0 0 100 100" preserveAspectRatio="none" aria-hidden="true"><path d="M0 1H100 M0 50H100 M0 99H100" fill="none" stroke="#e7e7eb" vector-effect="non-scaling-stroke"/>
        @if(hasData()){<polygon [attr.points]="points()[0].x+',100 '+line()+' '+points()[points().length-1].x+',100'" fill="#fce4ef"/><polyline [attr.points]="line()" fill="none" stroke="#c42d79" stroke-width="2.5" vector-effect="non-scaling-stroke"/>}
      </svg>
      @if(!hasData()){<strong class="overlay">{{report().days===null?'Sales series unavailable':'No Sales'}}<small>No daily sales reported for this period.</small></strong>}
      @if(marker();as p){<i class="dot" [style.left.%]="p.x" [style.top.%]="p.y"></i>}
      @if(selected()!==null && hasData() && marker();as p){<output>{{p.label}} · {{money(p.value)}}</output>}
    </div><div class="dates"><span>{{label(report().from)}}</span>@if(report().through!==report().from){<span>{{label(report().through)}}</span>}</div>
  </div>`,styles:[`
  :host{display:block}.legend,.axis,.dates,.overlay small{font-size:12px;color:var(--admin-muted)}.legend{display:flex;align-items:center;gap:8px}.legend i{width:20px;height:3px;background:var(--scg-primary)}.chart{display:grid;grid-template-columns:auto minmax(0,1fr);gap:8px;margin:20px 4px 0}.axis{display:flex;flex-direction:column;justify-content:space-between;text-align:right}.plot{height:185px;position:relative}.plot svg.area{position:absolute;width:100%;height:100%;inset:0}.dates{grid-column:2;display:flex;justify-content:space-between}.overlay{position:absolute;inset:25% 0 auto;text-align:center}.overlay small{display:block;font-weight:400}.dot{position:absolute;width:10px;height:10px;border:2px solid white;border-radius:50%;background:var(--scg-primary);transform:translate(-50%,-50%)}output{position:absolute;inset:4px 8px auto auto;background:#252525;color:white;border-radius:6px;padding:4px 8px;font-size:12px;pointer-events:none}`]})
export class DashboardSales {
  readonly report=input.required<Report>();
  readonly selected=signal<number|null>(null);
  readonly hasData=computed(()=>!!this.report().days?.length);
  readonly top=computed(()=>Math.max(1,...(this.report().days??[]).map(d=>d.gross)));
  readonly points=computed(()=>{
    const r=this.report(); if(!r.days?.length)return [];
    // The API groups only matching orders. Missing calendar dates within a successful report have no submitted sales.
    const totals=new Map(r.days.map(d=>[d.day.slice(0,10),d.gross]));
    const start=Date.parse(r.from), count=1+Math.round((Date.parse(r.through)-start)/dayMs);
    return Array.from({length:count},(_,i)=>{const date=new Date(start+i*dayMs);const value=totals.get(date.toISOString().slice(0,10))??0;
      return {x:count===1?50:100*i/(count-1),y:99-96*value/this.top(),label:dateLabel.format(date),value};});
  });
  readonly line=computed(()=>this.points().map(p=>`${p.x},${p.y}`).join(' '));
  readonly marker=computed(()=>this.points()[this.selected()??(this.points().length===1?0:-1)]);
  private readonly format=computed(()=>new Intl.NumberFormat('en-GB',{style:'currency',currency:this.report().currency}));
  money(n:number){return this.format().format(n);}
  label(day:string){return dateLabel.format(new Date(day));}
  inspect(event:PointerEvent){const box=(event.currentTarget as HTMLElement).getBoundingClientRect();const ratio=Math.max(0,Math.min(1,(event.clientX-box.left)/box.width));this.selected.set(Math.round(ratio*(this.points().length-1)));}
  navigate(event:KeyboardEvent){const delta=event.key==='ArrowRight'?1:event.key==='ArrowLeft'?-1:0;if(delta){event.preventDefault();this.selected.update(i=>Math.max(0,Math.min(this.points().length-1,(i??0)+delta)));}}
}

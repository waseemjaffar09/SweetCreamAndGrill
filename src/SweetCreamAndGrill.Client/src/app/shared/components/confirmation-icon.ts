import {Component,input} from '@angular/core';
import {LucideTrash2,LucideTriangleAlert,LucideLock,LucideCheck,LucidePause,LucideCreditCard} from '@lucide/angular';

export type ConfirmationIcon = 'trash'|'warning'|'lock'|'check'|'pause'|'payment';
export type Severity = 'normal'|'warning'|'danger';
@Component({selector:'scg-confirmation-icon',imports:[LucideTrash2,LucideTriangleAlert,LucideLock,LucideCheck,LucidePause,LucideCreditCard],host:{'aria-hidden':'true','[attr.data-severity]':'severity()'},template:`@switch(icon()){@case('trash'){<svg lucideTrash2></svg>}@case('warning'){<svg lucideTriangleAlert></svg>}@case('lock'){<svg lucideLock></svg>}@case('pause'){<svg lucidePause></svg>}@case('payment'){<svg lucideCreditCard></svg>}@default{<svg lucideCheck></svg>}}`,styles:`:host{display:grid;place-items:center;width:44px;height:44px;border-radius:50%;color:var(--scg-primary);background:var(--scg-light)}:host([data-severity=warning]){color:var(--scg-warning);background:color-mix(in srgb,currentColor 10%,white)}:host([data-severity=danger]){color:var(--scg-error);background:color-mix(in srgb,currentColor 9%,white)}svg{width:22px;height:22px}`})
export class ConfirmationBadge {icon=input<ConfirmationIcon>('check');severity=input<Severity>('normal');}

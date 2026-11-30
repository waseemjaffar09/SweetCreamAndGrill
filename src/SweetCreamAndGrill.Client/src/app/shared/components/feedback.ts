import { Component, inject, input, signal, Signal } from '@angular/core';
import { A11yModule } from '@angular/cdk/a11y';
import { firstValueFrom } from 'rxjs';
import { ConfirmationBadge, ConfirmationIcon, Severity } from './confirmation-icon';
import { CurrencyPipe } from '@angular/common';
import { MatDialog, MatDialogModule, MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { CONFIG } from '../../core/config';
@Component({selector:'scg-state',template:`<section class="card" aria-live="polite"><h2 [class.error]="error()">{{heading()}}</h2><p>{{detail()}}</p><ng-content /></section>`})
export class StatePanel {heading=input.required<string>();detail=input.required<string>();error=input(false)}
@Component({selector:'scg-price',imports:[CurrencyPipe],template:`<span class="price">{{amount() | currency:currency()}}</span>`})
export class Price {amount=input.required<number>();currency=input(inject(CONFIG).currency)}
export interface Confirmation {title:string;message:string;confirmLabel?:string;cancelLabel?:string;icon?:ConfirmationIcon;severity?:Severity;loading?:Signal<boolean>}
export const confirmationSize={width:'440px',maxWidth:'calc(100vw - 32px)',panelClass:'scg-confirm-panel'};
export function askConfirmation(dialog:MatDialog,data:Confirmation){return firstValueFrom(dialog.open<ConfirmDialog,Confirmation,boolean>(ConfirmDialog,{...confirmationSize,data}).afterClosed()).then(answer=>answer===true);}
export function discardDraft(dialog:MatDialog,message:string){return askConfirmation(dialog,{title:'Discard unsaved changes?',message,confirmLabel:'Discard Changes',cancelLabel:'Keep Editing',icon:'warning',severity:'warning'});}
@Component({selector:'scg-confirm',imports:[MatDialogModule,A11yModule,ConfirmationBadge],template:`
  <div class="scg-decision confirm-body">
    <scg-confirmation-icon [icon]="data.icon??'check'" [severity]="data.severity??'normal'"/>
    <h2 mat-dialog-title>{{data.title}}</h2>
    <mat-dialog-content>{{data.message}}</mat-dialog-content>
    <mat-dialog-actions>
      <button type="button" class="btn outline" cdkFocusInitial [disabled]="closing()||data.loading?.()" (click)="finish(false)">{{data.cancelLabel??'Cancel'}}</button>
      <button type="button" class="btn" [attr.data-severity]="data.severity" [disabled]="closing()||data.loading?.()" (click)="finish(true)">{{data.loading?.()?'Working…':action}}</button>
    </mat-dialog-actions>
  </div>`,styles:`
    /* Material's portal host is display:contents; the inner grid owns the inset. */
    .confirm-body { row-gap: 0; }
    .confirm-body > scg-confirmation-icon { margin-block-end: var(--s16); }
    .confirm-body > h2[mat-dialog-title] { margin-block-end: var(--s8); }
    .confirm-body > mat-dialog-actions { margin-block-start: var(--s24); }
  `})
export class ConfirmDialog {
 readonly data=inject<Confirmation>(MAT_DIALOG_DATA); readonly closing=signal(false);private ref=inject(MatDialogRef<ConfirmDialog,boolean>);
 readonly action=this.data.confirmLabel??this.data.title.replace(/\?$/, '');
 finish(result:boolean){if(this.closing()||this.data.loading?.())return;this.closing.set(true);this.ref.close(result);}
}
@Component({selector:'scg-field-errors',template:`@for (message of messages();track $index){<small class="error" role="alert">{{message}}</small>}`})
export class FieldErrors {messages=input.required<string[]>()}
